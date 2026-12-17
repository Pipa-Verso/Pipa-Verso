//! Atualizador do jogo.
//!
//! Fluxo: `canal/estavel.json` aponta a versão → baixa `manifesto.json` e
//! `manifesto.json.sig` → confere a assinatura Ed25519 com a chave pública embutida →
//! baixa só os arquivos que faltam ou mudaram (4 em paralelo, com retomada por Range)
//! para uma pasta temporária → confere o SHA-256 de cada um → troca tudo no fim.
//! Se algo falhar antes ou durante a troca, o jogo antigo continua inteiro.
//!
//! Layout dentro da pasta do jogo:
//!   .pipaverso/estado.json        versão instalada + cópia do manifesto
//!   .pipaverso/baixando/<versao>/  downloads em andamento (*.parte) e prontos
//!   .pipaverso/antigo/             arquivos antigos durante a troca
//!   .pipaverso/troca.json          diário da troca (se existir ao abrir, desfaz)

use base64::Engine;
use ed25519_dalek::{Signature, VerifyingKey};
use futures_util::StreamExt;
use serde::{Deserialize, Serialize};
use sha2::{Digest, Sha256};
use std::collections::HashMap;
use std::io::{Read, Write};
use std::path::{Component, Path, PathBuf};
use std::sync::atomic::{AtomicBool, AtomicU64, Ordering};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};
use tokio::io::AsyncWriteExt;
use tokio::sync::Semaphore;

pub const PASTA_INTERNA: &str = ".pipaverso";
pub const FOLGA_ESPACO: f64 = 1.10;
const TENTATIVAS: u32 = 4;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Canal {
    pub versao: String,
    /// Caminho do manifesto, relativo à URL base dos downloads (ou absoluto).
    pub manifesto: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
pub struct ArquivoManifesto {
    pub caminho: String,
    pub tamanho: u64,
    pub sha256: String,
    /// URL do arquivo; relativa ao manifesto ou absoluta.
    pub url: String,
    /// "gzip" quando o arquivo no servidor está comprimido.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub comprimido: Option<String>,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub tamanho_baixado: Option<u64>,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub sha256_baixado: Option<String>,
}

impl ArquivoManifesto {
    fn bytes_baixar(&self) -> u64 {
        self.tamanho_baixado.unwrap_or(self.tamanho)
    }
    fn sha_baixar(&self) -> &str {
        self.sha256_baixado.as_deref().unwrap_or(&self.sha256)
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Manifesto {
    pub versao: String,
    #[serde(default)]
    pub criado_em: Option<String>,
    #[serde(default = "exe_padrao")]
    pub executavel: String,
    pub arquivos: Vec<ArquivoManifesto>,
}

fn exe_padrao() -> String {
    "PipaVerse.exe".into()
}

impl Manifesto {
    pub fn tamanho_total(&self) -> u64 {
        self.arquivos.iter().map(|a| a.tamanho).sum()
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Estado {
    pub versao: String,
    pub manifesto: Manifesto,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Modo {
    /// Instala ou atualiza: compara com o estado salvo (rápido).
    Instalar,
    /// Confere o SHA-256 de todos os arquivos no disco e baixa os errados.
    Reparar,
}

#[derive(Debug)]
pub enum Erro {
    Rede(String),
    Assinatura,
    Manifesto(String),
    EspacoInsuficiente { precisa: u64, livre: u64 },
    Disco(String),
    HashErrado(String),
    Pausado,
}

impl std::fmt::Display for Erro {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            Erro::Rede(m) if m.contains("404") => write!(
                f,
                "Um arquivo do jogo não está no servidor de downloads ({m}). O jogo instalado continua igual."
            ),
            Erro::Rede(m) => write!(f, "Sem conexão com os downloads ({m}). O que já baixou fica guardado."),
            Erro::Assinatura => write!(
                f,
                "O manifesto do jogo não tem a assinatura do Pipa Verso. Nada foi instalado."
            ),
            Erro::Manifesto(m) => write!(f, "Manifesto inválido: {m}"),
            Erro::EspacoInsuficiente { precisa, livre } => write!(
                f,
                "Falta espaço: precisa de {} e o disco tem {} livres.",
                fmt_bytes(*precisa),
                fmt_bytes(*livre)
            ),
            Erro::Disco(m) => write!(f, "Erro no disco: {m}"),
            Erro::HashErrado(c) => write!(f, "O arquivo {c} chegou errado várias vezes."),
            Erro::Pausado => write!(f, "Pausado."),
        }
    }
}

impl Erro {
    pub fn codigo(&self) -> &'static str {
        match self {
            Erro::Rede(_) => "rede",
            Erro::Assinatura => "assinatura",
            Erro::Manifesto(_) => "manifesto",
            Erro::EspacoInsuficiente { .. } => "espaco",
            Erro::Disco(_) => "disco",
            Erro::HashErrado(_) => "hash",
            Erro::Pausado => "pausado",
        }
    }
}

pub fn fmt_bytes(b: u64) -> String {
    let b = b as f64;
    if b >= 1e9 {
        format!("{:.1} GB", b / 1e9).replace('.', ",")
    } else {
        format!("{:.0} MB", b / 1e6)
    }
}

fn disco<E: std::fmt::Display>(e: E) -> Erro {
    Erro::Disco(e.to_string())
}

// ---------------------------------------------------------------- assinatura

pub fn chave_publica(b64: &str) -> Result<VerifyingKey, Erro> {
    let bytes = base64::engine::general_purpose::STANDARD
        .decode(b64.trim())
        .map_err(|_| Erro::Assinatura)?;
    let arr: [u8; 32] = bytes.try_into().map_err(|_| Erro::Assinatura)?;
    VerifyingKey::from_bytes(&arr).map_err(|_| Erro::Assinatura)
}

/// Confere a assinatura destacada (base64) sobre os bytes exatos do manifesto.
pub fn conferir_assinatura(chave: &VerifyingKey, dados: &[u8], assinatura_b64: &str) -> Result<(), Erro> {
    let sig = base64::engine::general_purpose::STANDARD
        .decode(assinatura_b64.trim())
        .map_err(|_| Erro::Assinatura)?;
    let sig: [u8; 64] = sig.try_into().map_err(|_| Erro::Assinatura)?;
    chave
        .verify_strict(dados, &Signature::from_bytes(&sig))
        .map_err(|_| Erro::Assinatura)
}

/// Caminho seguro: relativo, sem `..`, sem raiz nem letra de disco.
pub fn caminho_seguro(rel: &str) -> Result<PathBuf, Erro> {
    let p = Path::new(rel);
    if rel.is_empty() || rel.contains(':') {
        return Err(Erro::Manifesto(format!("caminho inválido: {rel}")));
    }
    let mut out = PathBuf::new();
    for c in p.components() {
        match c {
            Component::Normal(s) => {
                if s.to_string_lossy().eq_ignore_ascii_case(PASTA_INTERNA) {
                    return Err(Erro::Manifesto(format!("caminho reservado: {rel}")));
                }
                out.push(s)
            }
            _ => return Err(Erro::Manifesto(format!("caminho inválido: {rel}"))),
        }
    }
    Ok(out)
}

fn validar(m: &Manifesto) -> Result<(), Erro> {
    let mut vistos = std::collections::HashSet::new();
    for a in &m.arquivos {
        let p = caminho_seguro(&a.caminho)?;
        if !vistos.insert(p.to_string_lossy().to_lowercase()) {
            return Err(Erro::Manifesto(format!("arquivo repetido: {}", a.caminho)));
        }
        if a.sha256.len() != 64 || hex::decode(&a.sha256).is_err() {
            return Err(Erro::Manifesto(format!("sha256 inválido: {}", a.caminho)));
        }
        if a.comprimido.is_some() && (a.sha256_baixado.is_none() || a.tamanho_baixado.is_none()) {
            return Err(Erro::Manifesto(format!("comprimido sem hash: {}", a.caminho)));
        }
        if let Some(c) = &a.comprimido {
            if c != "gzip" {
                return Err(Erro::Manifesto(format!("compressão desconhecida: {c}")));
            }
        }
    }
    caminho_seguro(&m.executavel)?;
    Ok(())
}

// ---------------------------------------------------------------- remoto

pub struct Remoto {
    pub canal: Canal,
    pub manifesto: Manifesto,
    pub url_manifesto: url::Url,
}

/// Texto da causa inteira do erro (o reqwest esconde o motivo real nas `source`).
pub fn causa(e: &dyn std::error::Error) -> String {
    let mut s = e.to_string();
    let mut atual = e.source();
    while let Some(c) = atual {
        s.push_str(": ");
        s.push_str(&c.to_string());
        atual = c.source();
    }
    s
}

async fn baixar_texto(cli: &reqwest::Client, u: &url::Url) -> Result<Vec<u8>, Erro> {
    let mut ultimo = String::new();
    for tentativa in 0..3u64 {
        if tentativa > 0 {
            tokio::time::sleep(Duration::from_millis(500 * tentativa)).await;
        }
        match cli.get(u.clone()).send().await {
            Ok(r) if r.status().is_success() => match r.bytes().await {
                Ok(b) => return Ok(b.to_vec()),
                Err(e) => ultimo = causa(&e),
            },
            Ok(r) if r.status().is_client_error() => {
                return Err(Erro::Rede(format!("{} em {}", r.status(), u.path())))
            }
            Ok(r) => ultimo = format!("{} em {}", r.status(), u.path()),
            Err(e) => ultimo = causa(&e),
        }
    }
    Err(Erro::Rede(ultimo))
}

/// Lê o canal e o manifesto assinado. Recusa qualquer manifesto sem assinatura válida.
pub async fn buscar_remoto(
    cli: &reqwest::Client,
    base_downloads: &str,
    canal: &str,
    chave: &VerifyingKey,
) -> Result<Remoto, Erro> {
    let base = url::Url::parse(&format!("{}/", base_downloads.trim_end_matches('/')))
        .map_err(|e| Erro::Manifesto(e.to_string()))?;
    let u_canal = base
        .join(&format!("canal/{canal}.json"))
        .map_err(|e| Erro::Manifesto(e.to_string()))?;
    let canal: Canal = serde_json::from_slice(&baixar_texto(cli, &u_canal).await?)
        .map_err(|e| Erro::Manifesto(format!("canal: {e}")))?;
    let u_man = base
        .join(&canal.manifesto)
        .map_err(|e| Erro::Manifesto(e.to_string()))?;
    let dados = baixar_texto(cli, &u_man).await?;
    let mut u_sig = u_man.clone();
    u_sig.set_path(&format!("{}.sig", u_man.path()));
    let sig = baixar_texto(cli, &u_sig).await?;
    conferir_assinatura(chave, &dados, &String::from_utf8_lossy(&sig))?;
    let manifesto: Manifesto =
        serde_json::from_slice(&dados).map_err(|e| Erro::Manifesto(e.to_string()))?;
    if manifesto.versao != canal.versao {
        return Err(Erro::Manifesto(format!(
            "o canal aponta {} mas o manifesto é {}",
            canal.versao, manifesto.versao
        )));
    }
    validar(&manifesto)?;
    Ok(Remoto { canal, manifesto, url_manifesto: u_man })
}

// ---------------------------------------------------------------- estado local

pub fn interna(pasta: &Path) -> PathBuf {
    pasta.join(PASTA_INTERNA)
}

pub fn ler_estado(pasta: &Path) -> Option<Estado> {
    let t = std::fs::read(interna(pasta).join("estado.json")).ok()?;
    serde_json::from_slice(&t).ok()
}

fn gravar_atomico(destino: &Path, dados: &[u8]) -> Result<(), Erro> {
    let tmp = destino.with_extension("tmp");
    {
        let mut f = std::fs::File::create(&tmp).map_err(disco)?;
        f.write_all(dados).map_err(disco)?;
        f.sync_all().map_err(disco)?;
    }
    std::fs::rename(&tmp, destino).map_err(disco)
}

#[derive(Serialize, Deserialize)]
struct Diario {
    /// caminhos já trocados (o antigo foi para antigo/ quando existia)
    trocados: Vec<String>,
    /// caminhos que existiam antes e foram para antigo/
    com_antigo: Vec<String>,
}

/// Se o launcher caiu no meio de uma troca, devolve os arquivos antigos.
pub fn desfazer_troca_pendente(pasta: &Path) -> Result<bool, Erro> {
    let dir = interna(pasta);
    let diario_p = dir.join("troca.json");
    let Ok(t) = std::fs::read(&diario_p) else { return Ok(false) };
    let d: Diario = serde_json::from_slice(&t).map_err(disco)?;
    desfazer(pasta, &d)?;
    let _ = std::fs::remove_file(&diario_p);
    let _ = std::fs::remove_dir_all(dir.join("antigo"));
    Ok(true)
}

fn desfazer(pasta: &Path, d: &Diario) -> Result<(), Erro> {
    let antigo = interna(pasta).join("antigo");
    for c in d.trocados.iter().rev() {
        let rel = caminho_seguro(c)?;
        let alvo = pasta.join(&rel);
        let _ = std::fs::remove_file(&alvo);
        if d.com_antigo.contains(c) {
            let velho = antigo.join(&rel);
            if velho.exists() {
                std::fs::rename(&velho, &alvo).map_err(disco)?;
            }
        }
    }
    // removidos (estavam em com_antigo mas não em trocados)
    for c in &d.com_antigo {
        if !d.trocados.contains(c) {
            let rel = caminho_seguro(c)?;
            let velho = antigo.join(&rel);
            if velho.exists() {
                let alvo = pasta.join(&rel);
                if let Some(p) = alvo.parent() {
                    let _ = std::fs::create_dir_all(p);
                }
                std::fs::rename(&velho, &alvo).map_err(disco)?;
            }
        }
    }
    Ok(())
}

pub fn sha256_arquivo(p: &Path, contador: Option<&AtomicU64>) -> std::io::Result<String> {
    let mut f = std::fs::File::open(p)?;
    let mut h = Sha256::new();
    let mut buf = vec![0u8; 1 << 20];
    loop {
        let n = f.read(&mut buf)?;
        if n == 0 {
            break;
        }
        h.update(&buf[..n]);
        if let Some(c) = contador {
            c.fetch_add(n as u64, Ordering::Relaxed);
        }
    }
    Ok(hex::encode(h.finalize()))
}

// ---------------------------------------------------------------- progresso

#[derive(Debug, Clone, Serialize)]
pub struct Progresso {
    /// "conferindo" | "baixando" | "instalando" | "pronto"
    pub fase: String,
    pub feito: u64,
    pub total: u64,
    pub velocidade_bps: u64,
    pub restante_s: Option<u64>,
    pub arquivos_faltando: usize,
}

#[derive(Default)]
pub struct Controle {
    pub pausar: AtomicBool,
    /// limite em bytes/s; 0 = sem limite
    pub limite_bps: AtomicU64,
}

struct Limitador {
    estado: Mutex<(f64, Instant)>,
}

impl Limitador {
    fn novo() -> Self {
        Limitador { estado: Mutex::new((0.0, Instant::now())) }
    }
    /// Balde de fichas compartilhado pelos 4 downloads.
    async fn consumir(&self, n: u64, limite: u64) {
        if limite == 0 {
            return;
        }
        let espera = {
            let mut e = self.estado.lock().unwrap();
            let agora = Instant::now();
            let dt = agora.duration_since(e.1).as_secs_f64();
            e.1 = agora;
            // até meio segundo de crédito acumulado
            e.0 = (e.0 + dt * limite as f64).min(limite as f64 * 0.5);
            e.0 -= n as f64;
            if e.0 < 0.0 {
                Duration::from_secs_f64(-e.0 / limite as f64)
            } else {
                Duration::ZERO
            }
        };
        if !espera.is_zero() {
            tokio::time::sleep(espera).await;
        }
    }
}

struct Ctx {
    cli: reqwest::Client,
    controle: Arc<Controle>,
    limitador: Limitador,
    feito: AtomicU64,
    recebido_sessao: AtomicU64,
    log: Box<dyn Fn(String) + Send + Sync>,
}

// ---------------------------------------------------------------- download

async fn baixar_um(ctx: &Ctx, url: url::Url, parte: &Path, tamanho: u64, sha: &str, nome: &str) -> Result<(), Erro> {
    if let Some(p) = parte.parent() {
        tokio::fs::create_dir_all(p).await.map_err(disco)?;
    }
    if tamanho == 0 && !parte.exists() {
        tokio::fs::File::create(parte).await.map_err(disco)?;
    }
    let mut contado: u64 = 0; // bytes deste arquivo já somados em ctx.feito
    let mut ja = tokio::fs::metadata(parte).await.map(|m| m.len()).unwrap_or(0);
    if ja > tamanho {
        let _ = tokio::fs::remove_file(parte).await;
        ja = 0;
    }
    ctx.feito.fetch_add(ja, Ordering::Relaxed);
    contado += ja;
    let mut erro_hash = 0;
    let mut tentativa = 0;
    loop {
        if ctx.controle.pausar.load(Ordering::Relaxed) {
            return Err(Erro::Pausado);
        }
        if ja == tamanho {
            let p = parte.to_path_buf();
            let h = tokio::task::spawn_blocking(move || sha256_arquivo(&p, None))
                .await
                .map_err(disco)?
                .map_err(disco)?;
            if h.eq_ignore_ascii_case(sha) {
                return Ok(());
            }
            erro_hash += 1;
            (ctx.log)(format!("hash errado em {nome}: baixando de novo ({erro_hash})"));
            let _ = tokio::fs::remove_file(parte).await;
            ctx.feito.fetch_sub(contado, Ordering::Relaxed);
            contado = 0;
            ja = 0;
            if erro_hash >= TENTATIVAS {
                return Err(Erro::HashErrado(nome.to_string()));
            }
            continue;
        }
        let mut req = ctx.cli.get(url.clone());
        if ja > 0 {
            req = req.header(reqwest::header::RANGE, format!("bytes={ja}-"));
            (ctx.log)(format!("retomando {nome} a partir de {ja} bytes"));
        }
        let resultado: Result<(), String> = async {
            let r = req.send().await.map_err(|e| causa(&e))?;
            let st = r.status();
            let mut f = if st == reqwest::StatusCode::PARTIAL_CONTENT && ja > 0 {
                tokio::fs::OpenOptions::new().append(true).open(parte).await.map_err(|e| e.to_string())?
            } else if st.is_success() {
                if ja > 0 {
                    (ctx.log)(format!("servidor sem Range em {nome}: recomeçando"));
                    ctx.feito.fetch_sub(contado, Ordering::Relaxed);
                    contado = 0;
                    ja = 0;
                }
                tokio::fs::File::create(parte).await.map_err(|e| e.to_string())?
            } else if st == reqwest::StatusCode::RANGE_NOT_SATISFIABLE {
                let _ = tokio::fs::remove_file(parte).await;
                ctx.feito.fetch_sub(contado, Ordering::Relaxed);
                contado = 0;
                ja = 0;
                return Err("416".into());
            } else {
                return Err(format!("HTTP {st}"));
            };
            let mut corpo = r.bytes_stream();
            while let Some(pedaco) = corpo.next().await {
                if ctx.controle.pausar.load(Ordering::Relaxed) {
                    f.flush().await.map_err(|e| e.to_string())?;
                    return Err("pausado".into());
                }
                let pedaco = pedaco.map_err(|e| causa(&e))?;
                let n = pedaco.len() as u64;
                if ja + n > tamanho {
                    return Err("arquivo maior que o manifesto".into());
                }
                ctx.limitador.consumir(n, ctx.controle.limite_bps.load(Ordering::Relaxed)).await;
                f.write_all(&pedaco).await.map_err(|e| e.to_string())?;
                ja += n;
                contado += n;
                ctx.feito.fetch_add(n, Ordering::Relaxed);
                ctx.recebido_sessao.fetch_add(n, Ordering::Relaxed);
            }
            f.flush().await.map_err(|e| e.to_string())?;
            if ja < tamanho {
                return Err("conexão terminou antes do fim".into());
            }
            Ok(())
        }
        .await;
        match resultado {
            Ok(()) => continue, // confere o hash no topo do laço
            Err(e) if e == "pausado" => return Err(Erro::Pausado),
            Err(e) if e == "arquivo maior que o manifesto" => {
                let _ = tokio::fs::remove_file(parte).await;
                ctx.feito.fetch_sub(contado, Ordering::Relaxed);
                contado = 0;
                ja = 0;
                erro_hash += 1;
                if erro_hash >= TENTATIVAS {
                    return Err(Erro::HashErrado(nome.to_string()));
                }
            }
            Err(e) => {
                tentativa += 1;
                (ctx.log)(format!("{nome}: {e} (tentativa {tentativa}/{TENTATIVAS})"));
                if tentativa >= TENTATIVAS {
                    return Err(Erro::Rede(e));
                }
                tokio::time::sleep(Duration::from_millis(400 * tentativa as u64)).await;
                // o arquivo parcial fica: a próxima tentativa retoma com Range
                ja = tokio::fs::metadata(parte).await.map(|m| m.len()).unwrap_or(0);
            }
        }
    }
}

fn descomprimir(origem: &Path, destino: &Path) -> Result<String, Erro> {
    let f = std::fs::File::open(origem).map_err(disco)?;
    let mut gz = flate2::read::GzDecoder::new(std::io::BufReader::new(f));
    let mut out = std::fs::File::create(destino).map_err(disco)?;
    let mut h = Sha256::new();
    let mut buf = vec![0u8; 1 << 20];
    loop {
        let n = gz.read(&mut buf).map_err(disco)?;
        if n == 0 {
            break;
        }
        h.update(&buf[..n]);
        out.write_all(&buf[..n]).map_err(disco)?;
    }
    out.sync_all().map_err(disco)?;
    Ok(hex::encode(h.finalize()))
}

// ---------------------------------------------------------------- espaço livre

/// Espaço livre no disco da pasta (sobe até achar uma pasta que exista).
pub fn espaco_livre(p: &Path) -> Option<u64> {
    let mut atual = Some(p);
    while let Some(c) = atual {
        if c.exists() {
            return crate::sistema::livre_em(c);
        }
        atual = c.parent();
    }
    None
}

// ---------------------------------------------------------------- operação principal

pub enum Fim {
    Pronto { versao: String, baixados: usize },
    Pausado,
}

pub struct Pedido<'a> {
    pub cli: reqwest::Client,
    pub remoto: &'a Remoto,
    pub pasta: PathBuf,
    pub modo: Modo,
    pub controle: Arc<Controle>,
    pub paralelos: usize,
}

/// Lista o que precisa ser baixado. No modo Reparar confere o SHA-256 de tudo.
fn precisa_baixar(
    pasta: &Path,
    manifesto: &Manifesto,
    modo: Modo,
    conferido: &AtomicU64,
) -> Result<Vec<ArquivoManifesto>, Erro> {
    let estado = ler_estado(pasta);
    let antigos: HashMap<String, String> = estado
        .map(|e| e.manifesto.arquivos.into_iter().map(|a| (a.caminho, a.sha256)).collect())
        .unwrap_or_default();
    let mut falta = Vec::new();
    for a in &manifesto.arquivos {
        let alvo = pasta.join(caminho_seguro(&a.caminho)?);
        let tam_ok = std::fs::metadata(&alvo).map(|m| m.len() == a.tamanho).unwrap_or(false);
        let ok = match modo {
            Modo::Instalar => tam_ok && antigos.get(&a.caminho).is_some_and(|h| h.eq_ignore_ascii_case(&a.sha256)),
            Modo::Reparar => {
                tam_ok
                    && sha256_arquivo(&alvo, Some(conferido))
                        .map(|h| h.eq_ignore_ascii_case(&a.sha256))
                        .unwrap_or(false)
            }
        };
        if !ok {
            falta.push(a.clone());
        }
    }
    Ok(falta)
}

/// Instala, atualiza ou repara. Chama `ao_progredir` a cada ~250 ms.
pub async fn executar(
    pedido: Pedido<'_>,
    ao_progredir: impl Fn(Progresso) + Send + Sync + 'static,
    log: impl Fn(String) + Send + Sync + 'static,
) -> Result<Fim, Erro> {
    let pasta = pedido.pasta.clone();
    std::fs::create_dir_all(interna(&pasta)).map_err(disco)?;
    if desfazer_troca_pendente(&pasta)? {
        log("troca anterior interrompida: arquivos antigos devolvidos".into());
    }
    let man = pedido.remoto.manifesto.clone();
    let ao_progredir = Arc::new(ao_progredir);

    // 1) o que falta
    let conferido = Arc::new(AtomicU64::new(0));
    let falta = {
        let (p, m, modo, c) = (pasta.clone(), man.clone(), pedido.modo, conferido.clone());
        let total = if modo == Modo::Reparar { man.tamanho_total() } else { 0 };
        let prog = ao_progredir.clone();
        let fim = Arc::new(AtomicBool::new(false));
        let fim2 = fim.clone();
        let c2 = conferido.clone();
        let vigia = tokio::spawn(async move {
            while !fim2.load(Ordering::Relaxed) {
                prog(Progresso {
                    fase: "conferindo".into(),
                    feito: c2.load(Ordering::Relaxed),
                    total,
                    velocidade_bps: 0,
                    restante_s: None,
                    arquivos_faltando: 0,
                });
                tokio::time::sleep(Duration::from_millis(250)).await;
            }
        });
        let r = tokio::task::spawn_blocking(move || precisa_baixar(&p, &m, modo, &c)).await.map_err(disco)?;
        fim.store(true, Ordering::Relaxed);
        let _ = vigia.await;
        r?
    };
    log(format!("{} de {} arquivos para baixar", falta.len(), man.arquivos.len()));

    // 2) espaço: o que vai baixar + 10% de folga
    let total_baixar: u64 = falta.iter().map(|a| a.bytes_baixar() + if a.comprimido.is_some() { a.tamanho } else { 0 }).sum();
    let staging = interna(&pasta).join("baixando").join(&man.versao);
    let ja_baixado: u64 = falta
        .iter()
        .filter_map(|a| {
            let rel = caminho_seguro(&a.caminho).ok()?;
            std::fs::metadata(staging.join(format!("{}.parte", rel.display()))).ok().map(|m| m.len())
        })
        .sum();
    let precisa = ((total_baixar.saturating_sub(ja_baixado)) as f64 * FOLGA_ESPACO) as u64;
    if let Some(livre) = espaco_livre(&pasta) {
        if livre < precisa {
            return Err(Erro::EspacoInsuficiente { precisa, livre });
        }
    }

    // limpa downloads de versões antigas que ficaram pela metade
    if let Ok(rd) = std::fs::read_dir(interna(&pasta).join("baixando")) {
        for e in rd.flatten() {
            if e.file_name().to_string_lossy() != man.versao {
                let _ = std::fs::remove_dir_all(e.path());
            }
        }
    }

    // 3) downloads em paralelo
    let total_dl: u64 = falta.iter().map(|a| a.bytes_baixar()).sum();
    let ctx = Arc::new(Ctx {
        cli: pedido.cli.clone(),
        controle: pedido.controle.clone(),
        limitador: Limitador::novo(),
        feito: AtomicU64::new(0),
        recebido_sessao: AtomicU64::new(0),
        log: Box::new(log),
    });
    let restantes = Arc::new(AtomicU64::new(falta.len() as u64));
    let fim_dl = Arc::new(AtomicBool::new(false));
    let vigia = {
        let (ctx, prog, fim, rest) = (ctx.clone(), ao_progredir.clone(), fim_dl.clone(), restantes.clone());
        tokio::spawn(async move {
            let inicio = Instant::now();
            let mut vel_media = 0f64;
            let mut ultimo = (Instant::now(), 0u64);
            while !fim.load(Ordering::Relaxed) {
                tokio::time::sleep(Duration::from_millis(250)).await;
                let rec = ctx.recebido_sessao.load(Ordering::Relaxed);
                let dt = ultimo.0.elapsed().as_secs_f64().max(0.001);
                let inst = (rec - ultimo.1) as f64 / dt;
                ultimo = (Instant::now(), rec);
                vel_media = if inicio.elapsed().as_secs_f64() < 1.0 { inst } else { vel_media * 0.8 + inst * 0.2 };
                let feito = ctx.feito.load(Ordering::Relaxed).min(total_dl);
                let restante = if vel_media > 1.0 {
                    Some(((total_dl - feito) as f64 / vel_media) as u64)
                } else {
                    None
                };
                prog(Progresso {
                    fase: "baixando".into(),
                    feito,
                    total: total_dl,
                    velocidade_bps: vel_media as u64,
                    restante_s: restante,
                    arquivos_faltando: rest.load(Ordering::Relaxed) as usize,
                });
            }
        })
    };

    let sem = Arc::new(Semaphore::new(pedido.paralelos.max(1)));
    let mut tarefas = Vec::new();
    for a in falta.clone() {
        let (ctx, sem, staging, base, rest) =
            (ctx.clone(), sem.clone(), staging.clone(), pedido.remoto.url_manifesto.clone(), restantes.clone());
        tarefas.push(tokio::spawn(async move {
            let _vaga = sem.acquire_owned().await.unwrap();
            let rel = caminho_seguro(&a.caminho)?;
            let pronto = staging.join(&rel);
            let parte = staging.join(format!("{}.parte", rel.display()));
            if pronto.exists() && tokio::fs::metadata(&pronto).await.map(|m| m.len() == a.tamanho).unwrap_or(false) {
                // já baixado e conferido numa sessão anterior
                ctx.feito.fetch_add(a.bytes_baixar(), Ordering::Relaxed);
                rest.fetch_sub(1, Ordering::Relaxed);
                return Ok::<(), Erro>(());
            }
            let url = base.join(&a.url).map_err(|e| Erro::Manifesto(e.to_string()))?;
            baixar_um(&ctx, url, &parte, a.bytes_baixar(), a.sha_baixar(), &a.caminho).await?;
            if a.comprimido.is_some() {
                let (o, d) = (parte.clone(), pronto.clone());
                let h = tokio::task::spawn_blocking(move || descomprimir(&o, &d)).await.map_err(disco)??;
                if !h.eq_ignore_ascii_case(&a.sha256) {
                    let _ = std::fs::remove_file(&pronto);
                    let _ = std::fs::remove_file(&parte);
                    return Err(Erro::HashErrado(a.caminho.clone()));
                }
                let _ = std::fs::remove_file(&parte);
            } else {
                std::fs::rename(&parte, &pronto).map_err(disco)?;
            }
            rest.fetch_sub(1, Ordering::Relaxed);
            Ok(())
        }));
    }
    let mut primeiro_erro: Option<Erro> = None;
    for t in tarefas {
        match t.await {
            Ok(Ok(())) => {}
            Ok(Err(e)) => {
                if primeiro_erro.is_none() || matches!(primeiro_erro, Some(Erro::Pausado)) {
                    if !matches!(e, Erro::Pausado) {
                        // erro real: para os outros downloads (ficam .parte para retomar)
                        pedido.controle.pausar.store(true, Ordering::Relaxed);
                    }
                    primeiro_erro = Some(e);
                }
            }
            Err(e) => primeiro_erro = Some(Erro::Disco(e.to_string())),
        }
    }
    fim_dl.store(true, Ordering::Relaxed);
    let _ = vigia.await;
    if let Some(e) = primeiro_erro {
        pedido.controle.pausar.store(false, Ordering::Relaxed);
        return match e {
            Erro::Pausado => Ok(Fim::Pausado),
            e => Err(e),
        };
    }

    // 4) troca: tudo baixado e conferido; agora move para o lugar
    ao_progredir(Progresso {
        fase: "instalando".into(),
        feito: total_dl,
        total: total_dl,
        velocidade_bps: 0,
        restante_s: None,
        arquivos_faltando: 0,
    });
    trocar(&pasta, &staging, &falta, &man)?;
    (ctx.log)(format!("versão {} instalada ({} arquivos trocados)", man.versao, falta.len()));
    Ok(Fim::Pronto { versao: man.versao.clone(), baixados: falta.len() })
}

fn trocar(pasta: &Path, staging: &Path, novos: &[ArquivoManifesto], man: &Manifesto) -> Result<(), Erro> {
    let dir = interna(pasta);
    let antigo = dir.join("antigo");
    let _ = std::fs::remove_dir_all(&antigo);
    let diario_p = dir.join("troca.json");
    let mut d = Diario { trocados: vec![], com_antigo: vec![] };

    // arquivos da versão anterior que não existem mais na nova
    let removidos: Vec<String> = ler_estado(pasta)
        .map(|e| {
            e.manifesto
                .arquivos
                .into_iter()
                .map(|a| a.caminho)
                .filter(|c| !man.arquivos.iter().any(|n| n.caminho.eq_ignore_ascii_case(c)))
                .collect()
        })
        .unwrap_or_default();

    let r = (|| -> Result<(), Erro> {
        for a in novos {
            let rel = caminho_seguro(&a.caminho)?;
            let alvo = pasta.join(&rel);
            if alvo.exists() {
                let velho = antigo.join(&rel);
                std::fs::create_dir_all(velho.parent().unwrap()).map_err(disco)?;
                std::fs::rename(&alvo, &velho).map_err(disco)?;
                d.com_antigo.push(a.caminho.clone());
            }
            gravar_atomico(&diario_p, &serde_json::to_vec(&d).unwrap())?;
            if let Some(p) = alvo.parent() {
                std::fs::create_dir_all(p).map_err(disco)?;
            }
            std::fs::rename(staging.join(&rel), &alvo).map_err(disco)?;
            d.trocados.push(a.caminho.clone());
            gravar_atomico(&diario_p, &serde_json::to_vec(&d).unwrap())?;
        }
        for c in &removidos {
            let rel = caminho_seguro(c)?;
            let alvo = pasta.join(&rel);
            if alvo.exists() {
                let velho = antigo.join(&rel);
                std::fs::create_dir_all(velho.parent().unwrap()).map_err(disco)?;
                std::fs::rename(&alvo, &velho).map_err(disco)?;
                d.com_antigo.push(c.clone());
                gravar_atomico(&diario_p, &serde_json::to_vec(&d).unwrap())?;
            }
        }
        let estado = Estado { versao: man.versao.clone(), manifesto: man.clone() };
        gravar_atomico(&dir.join("estado.json"), &serde_json::to_vec_pretty(&estado).unwrap())
    })();

    match r {
        Ok(()) => {
            let _ = std::fs::remove_file(&diario_p);
            let _ = std::fs::remove_dir_all(&antigo);
            let _ = std::fs::remove_dir_all(staging);
            Ok(())
        }
        Err(e) => {
            // devolve a versão antiga; os novos voltam para o staging não importa: baixam de novo se preciso
            let _ = desfazer(pasta, &d);
            let _ = std::fs::remove_file(&diario_p);
            let _ = std::fs::remove_dir_all(&antigo);
            Err(e)
        }
    }
}

#[cfg(test)]
mod testes {
    use super::*;

    #[test]
    fn caminho_seguro_recusa_fuga() {
        assert!(caminho_seguro("../x.dll").is_err());
        assert!(caminho_seguro("C:/Windows/x").is_err());
        assert!(caminho_seguro("/abs").is_err());
        assert!(caminho_seguro(".pipaverso/estado.json").is_err());
        assert!(caminho_seguro("PipaVerse_Data/level0").is_ok());
    }

    #[test]
    fn assinatura_errada_recusada() {
        let chave = ed25519_dalek::SigningKey::from_bytes(&[7u8; 32]);
        let outra = ed25519_dalek::SigningKey::from_bytes(&[9u8; 32]);
        use ed25519_dalek::Signer;
        let dados = b"{\"versao\":\"1\"}";
        let sig = base64::engine::general_purpose::STANDARD.encode(outra.sign(dados).to_bytes());
        assert!(conferir_assinatura(&chave.verifying_key(), dados, &sig).is_err());
        let sig_ok = base64::engine::general_purpose::STANDARD.encode(chave.sign(dados).to_bytes());
        assert!(conferir_assinatura(&chave.verifying_key(), dados, &sig_ok).is_ok());
        assert!(conferir_assinatura(&chave.verifying_key(), b"{\"versao\":\"2\"}", &sig_ok).is_err());
    }
}
