//! Launcher do Pipa Verso.
//!
//! Telas (ui/): Entrar → Instalar → Ativar o beta → Início → Configurações.
//! Quem decide se a pessoa joga é o servidor: o launcher só guarda a sessão,
//! baixa o jogo conferido e pede o bilhete de uso único para abrir o jogo.

pub mod atualizador;
pub mod config;
pub mod conta;
pub mod sistema;

use atualizador::{Controle, Fim, Modo, Progresso};
use config::Config;
use conta::{Cliente, ErroApi, Sessao, Situacao};
use serde::Serialize;
use serde_json::{json, Value};
use std::path::{Path, PathBuf};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Mutex};
use tauri::{AppHandle, Emitter, Manager, State};

pub struct App {
    dir: PathBuf,
    cfg: Mutex<Config>,
    sessao: Mutex<Option<Sessao>>,
    controle: Mutex<Option<Arc<Controle>>>,
    ocupado: AtomicBool,
}

type R<T> = Result<T, ErroApi>;

impl App {
    fn cfg(&self) -> Config {
        self.cfg.lock().unwrap().clone()
    }
    fn cliente(&self) -> Cliente {
        Cliente::novo(&self.cfg().servidor_efetivo(), config::SERVER_KEY)
    }
    fn salvar_cfg(&self, f: impl FnOnce(&mut Config)) {
        let mut c = self.cfg.lock().unwrap();
        f(&mut c);
        c.gravar(&self.dir);
    }

    /// Sessão válida: renova se faltar menos de 5 minutos.
    async fn sessao_valida(&self) -> R<Sessao> {
        let s = self.sessao.lock().unwrap().clone();
        let Some(s) = s else {
            return Err(ErroApi::novo("sessao_expirada", "Entre na sua conta."));
        };
        if conta::segundos_restantes(&s.token) > 300 {
            return Ok(s);
        }
        match self.cliente().renovar(&s).await {
            Ok(nova) => {
                let _ = conta::gravar_sessao(&self.dir, &nova);
                *self.sessao.lock().unwrap() = Some(nova.clone());
                Ok(nova)
            }
            Err(e) => {
                if e.erro == "sessao_expirada" {
                    conta::apagar_sessao(&self.dir);
                    *self.sessao.lock().unwrap() = None;
                }
                Err(e)
            }
        }
    }

    /// RPC com a sessão; se o servidor recusar o token, esquece a sessão.
    async fn rpc(&self, nome: &str, corpo: Value) -> R<Value> {
        let s = self.sessao_valida().await?;
        let r = self.cliente().rpc(&s, nome, corpo).await;
        if let Err(e) = &r {
            if e.erro == "sessao_expirada" {
                conta::apagar_sessao(&self.dir);
                *self.sessao.lock().unwrap() = None;
            }
        }
        r
    }

    async fn situacao(&self) -> R<Situacao> {
        let v = self.rpc("conta_situacao", json!({})).await?;
        let mut s: Situacao =
            serde_json::from_value(v).map_err(|_| ErroApi::novo("erro_servidor", "Resposta estranha do servidor."))?;
        // o servidor não devolve o e-mail: o launcher lembra o que foi usado no login
        if s.email.is_empty() {
            s.email = self.cfg().email_conta.unwrap_or_default();
        }
        if s.versao_minima.as_deref() == Some("") {
            s.versao_minima = None;
        }
        Ok(s)
    }
}

fn pasta_atual(app: &App) -> Option<PathBuf> {
    app.cfg().pasta_jogo.map(PathBuf::from)
}

fn versao_instalada(p: &Path) -> Option<String> {
    atualizador::ler_estado(p).map(|e| e.versao)
}

fn exe_do_jogo(p: &Path) -> Option<PathBuf> {
    let e = atualizador::ler_estado(p)?;
    let exe = p.join(atualizador::caminho_seguro(&e.manifesto.executavel).ok()?);
    exe.exists().then_some(exe)
}

// ------------------------------------------------------------------ comandos

#[derive(Serialize)]
struct Inicio {
    logado: bool,
    offline: bool,
    situacao: Option<Situacao>,
    pasta_jogo: Option<String>,
    pasta_sugerida: String,
    versao_instalada: Option<String>,
    jogo_pronto: bool,
    limite_kbps: u64,
    versao_launcher: String,
    modo_teste: bool,
    servidor: String,
}

#[tauri::command]
async fn inicio(app: State<'_, App>) -> R<Inicio> {
    let tem = app.sessao.lock().unwrap().is_some();
    let (mut logado, mut offline, mut situacao) = (false, false, None);
    if tem {
        match app.situacao().await {
            Ok(s) => {
                logado = true;
                situacao = Some(s);
            }
            Err(e) if e.erro == "sem_conexao" => {
                logado = true;
                offline = true;
            }
            Err(_) => {
                conta::apagar_sessao(&app.dir);
                *app.sessao.lock().unwrap() = None;
            }
        }
    }
    let cfg = app.cfg();
    let pasta = cfg.pasta_jogo.clone();
    let vi = pasta.as_deref().and_then(|p| versao_instalada(Path::new(p)));
    let pronto = pasta.as_deref().and_then(|p| exe_do_jogo(Path::new(p))).is_some();
    Ok(Inicio {
        logado,
        offline,
        situacao,
        pasta_jogo: pasta,
        pasta_sugerida: sistema::pasta_sugerida(),
        versao_instalada: vi,
        jogo_pronto: pronto,
        limite_kbps: cfg.limite_kbps,
        versao_launcher: env!("CARGO_PKG_VERSION").into(),
        modo_teste: config::modo_teste(),
        servidor: cfg.servidor_efetivo(),
    })
}

#[tauri::command]
async fn entrar(app: State<'_, App>, email: String, senha: String) -> R<Situacao> {
    let email = email.trim().to_lowercase();
    if !email.contains('@') || senha.is_empty() {
        return Err(ErroApi::novo("campos", "Preencha o e-mail e a senha."));
    }
    let s = app.cliente().entrar(&email, &senha).await?;
    drop(senha);
    conta::gravar_sessao(&app.dir, &s).map_err(|_| ErroApi::novo("disco", "Não deu para guardar a sessão neste PC."))?;
    *app.sessao.lock().unwrap() = Some(s);
    app.salvar_cfg(|c| c.email_conta = Some(email.clone()));
    let sit = app.situacao().await?;
    if !sit.email_confirmado {
        conta::apagar_sessao(&app.dir);
        *app.sessao.lock().unwrap() = None;
        return Err(ErroApi::novo(
            "email_nao_confirmado",
            "Confirme seu e-mail antes de entrar. O código foi enviado quando você criou a conta.",
        ));
    }
    Ok(sit)
}

#[tauri::command]
fn sair(app: State<'_, App>) {
    app.salvar_cfg(|c| c.email_conta = None);
    conta::apagar_sessao(&app.dir);
    *app.sessao.lock().unwrap() = None;
}

#[tauri::command]
async fn situacao(app: State<'_, App>) -> R<Situacao> {
    app.situacao().await
}

#[tauri::command]
async fn ativar_beta(app: State<'_, App>, codigo: String) -> R<Situacao> {
    let codigo: String = codigo.to_uppercase().chars().filter(|c| c.is_ascii_alphanumeric() || *c == '-').collect();
    app.rpc("beta_ativar", json!({ "codigo": codigo })).await?;
    app.situacao().await
}

#[tauri::command]
fn discos() -> Vec<sistema::Disco> {
    sistema::discos()
}

#[tauri::command]
async fn escolher_pasta(janela: AppHandle) -> Option<String> {
    use tauri_plugin_dialog::DialogExt;
    let h = janela.clone();
    tokio::task::spawn_blocking(move || {
        h.dialog().file().set_title("Onde instalar o Pipa Verso").blocking_pick_folder()
    })
    .await
    .ok()
    .flatten()
    .and_then(|f| f.into_path().ok())
    .map(|p| {
        // instala numa subpasta própria, nunca direto na raiz escolhida
        if p.file_name().map(|n| n.to_string_lossy().to_lowercase().contains("pipa")).unwrap_or(false) {
            p
        } else {
            p.join("Pipa Verso")
        }
    })
    .map(|p| p.to_string_lossy().to_string())
}

#[derive(Serialize)]
struct InfoJogo {
    versao_remota: String,
    versao_instalada: Option<String>,
    tamanho_total: u64,
    precisa: u64,
    livre: Option<u64>,
    atualizar: bool,
    versao_minima: Option<String>,
}

fn erro_dl(e: atualizador::Erro) -> ErroApi {
    ErroApi::novo(e.codigo(), &e.to_string())
}

fn cliente_downloads() -> reqwest::Client {
    reqwest::Client::builder()
        .connect_timeout(std::time::Duration::from_secs(15))
        .read_timeout(std::time::Duration::from_secs(30))
        .user_agent(concat!("PipaVersoLauncher/", env!("CARGO_PKG_VERSION")))
        .build()
        .unwrap()
}

/// O que tem no servidor de downloads e quanto espaço precisa na pasta.
#[tauri::command]
async fn info_jogo(app: State<'_, App>, pasta: String) -> R<InfoJogo> {
    let cfg = app.cfg();
    let chave = atualizador::chave_publica(&config::chave_publica()).map_err(erro_dl)?;
    let remoto = atualizador::buscar_remoto(&cliente_downloads(), &cfg.downloads_efetivo(), &cfg.canal, &chave)
        .await
        .map_err(erro_dl)?;
    let p = PathBuf::from(&pasta);
    let vi = versao_instalada(&p);
    let total = remoto.manifesto.tamanho_total();
    Ok(InfoJogo {
        versao_remota: remoto.manifesto.versao.clone(),
        atualizar: vi.as_deref().is_some_and(|v| v != remoto.manifesto.versao),
        versao_instalada: vi,
        tamanho_total: total,
        precisa: (total as f64 * atualizador::FOLGA_ESPACO) as u64,
        livre: atualizador::espaco_livre(&p),
        versao_minima: None,
    })
}

#[derive(Clone, Serialize)]
struct FimInstalacao {
    status: String,
    erro: Option<ErroApi>,
    versao: Option<String>,
}

#[tauri::command]
async fn instalar(janela: AppHandle, app: State<'_, App>, pasta: String, modo: Modo) -> R<()> {
    if app.ocupado.swap(true, Ordering::SeqCst) {
        return Err(ErroApi::novo("ocupado", "Já tem um download em andamento."));
    }
    let cfg = app.cfg();
    let controle = Arc::new(Controle::default());
    controle.limite_bps.store(cfg.limite_kbps * 1024, Ordering::Relaxed);
    *app.controle.lock().unwrap() = Some(controle.clone());
    app.salvar_cfg(|c| c.pasta_jogo = Some(pasta.clone()));
    sistema::registrar_pasta_jogo(&pasta);

    let h = janela.clone();
    tauri::async_runtime::spawn(async move {
        let r = async {
            let chave = atualizador::chave_publica(&config::chave_publica())?;
            let cli = cliente_downloads();
            let remoto = atualizador::buscar_remoto(&cli, &cfg.downloads_efetivo(), &cfg.canal, &chave).await?;
            let h2 = h.clone();
            atualizador::executar(
                atualizador::Pedido { cli, remoto: &remoto, pasta: PathBuf::from(&pasta), modo, controle, paralelos: 4 },
                move |p: Progresso| {
                    let _ = h2.emit("progresso", p);
                },
                |linha| eprintln!("[atualizador] {linha}"),
            )
            .await
        }
        .await;
        let fim = match r {
            Ok(Fim::Pronto { versao, .. }) => FimInstalacao { status: "pronto".into(), erro: None, versao: Some(versao) },
            Ok(Fim::Pausado) => FimInstalacao { status: "pausado".into(), erro: None, versao: None },
            Err(e) => FimInstalacao { status: "erro".into(), erro: Some(erro_dl(e)), versao: None },
        };
        let st = h.state::<App>();
        st.ocupado.store(false, Ordering::SeqCst);
        *st.controle.lock().unwrap() = None;
        let _ = h.emit("instalacao", fim);
    });
    Ok(())
}

#[tauri::command]
fn pausar(app: State<'_, App>) {
    if let Some(c) = app.controle.lock().unwrap().as_ref() {
        c.pausar.store(true, Ordering::Relaxed);
    }
}

#[tauri::command]
fn definir_limite(app: State<'_, App>, kbps: u64) {
    app.salvar_cfg(|c| c.limite_kbps = kbps);
    if let Some(c) = app.controle.lock().unwrap().as_ref() {
        c.limite_bps.store(kbps * 1024, Ordering::Relaxed);
    }
}

#[tauri::command]
fn definir_pasta(app: State<'_, App>, pasta: String) -> R<()> {
    if app.ocupado.load(Ordering::SeqCst) {
        return Err(ErroApi::novo("ocupado", "Espere o download terminar ou pause antes de trocar a pasta."));
    }
    sistema::registrar_pasta_jogo(&pasta);
    app.salvar_cfg(|c| c.pasta_jogo = Some(pasta));
    Ok(())
}

#[tauri::command]
async fn jogar(app: State<'_, App>) -> R<()> {
    let pasta = pasta_atual(&app).ok_or_else(|| ErroApi::novo("sem_jogo", "Instale o jogo primeiro."))?;
    let exe = exe_do_jogo(&pasta).ok_or_else(|| ErroApi::novo("sem_jogo", "Não achei o jogo na pasta. Use Verificar arquivos nas Configurações."))?;
    let sit = app.situacao().await?;
    if sit.beta_aberto == Some(false) {
        return Err(ErroApi::novo("beta_fechado", "O beta está fechado agora. Avisamos quando abrir de novo."));
    }
    if !sit.beta {
        return Err(ErroApi::novo("sem_beta", "Sua conta ainda não tem o código do beta."));
    }
    if let (Some(min), Some(vi)) = (sit.versao_minima.as_deref(), versao_instalada(&pasta)) {
        if config::versao_menor(&vi, min) {
            return Err(ErroApi::novo("versao_velha", "Tem uma versão nova do jogo. Clique em Atualizar antes de jogar."));
        }
    }
    let v = app.rpc("launcher_bilhete", json!({})).await?;
    let bilhete = v
        .get("bilhete")
        .and_then(|b| b.as_str())
        .ok_or_else(|| ErroApi::novo("erro_servidor", "O servidor não mandou o bilhete."))?;
    std::process::Command::new(&exe)
        .arg(format!("--bilhete={bilhete}"))
        .current_dir(&pasta)
        .spawn()
        .map_err(|e| ErroApi::novo("abrir", &format!("Não deu para abrir o jogo: {e}")))?;
    Ok(())
}

#[tauri::command]
async fn status_servidor(app: State<'_, App>) -> R<Value> {
    let ms = app.cliente().saude().await;
    Ok(json!({ "online": ms.is_some(), "ms": ms }))
}

#[tauri::command]
async fn noticias(app: State<'_, App>) -> R<Value> {
    let u = format!("{}/noticias/beta.json", app.cfg().downloads_efetivo().trim_end_matches('/'));
    let r = cliente_downloads().get(u).send().await;
    match r {
        Ok(r) if r.status().is_success() => Ok(r.json::<Value>().await.unwrap_or(json!([]))),
        _ => Ok(json!([])),
    }
}

#[tauri::command]
fn abrir_site(janela: AppHandle, app: State<'_, App>, qual: String) -> R<()> {
    use tauri_plugin_opener::OpenerExt;
    let url = app.cfg().site_efetivo(qual == "senha");
    janela
        .opener()
        .open_url(url, None::<&str>)
        .map_err(|_| ErroApi::novo("abrir", "Não deu para abrir o navegador."))
}

#[tauri::command]
async fn abrir_pasta_jogo(janela: AppHandle, app: State<'_, App>) -> R<()> {
    use tauri_plugin_opener::OpenerExt;
    let p = pasta_atual(&app).ok_or_else(|| ErroApi::novo("sem_jogo", "Nenhuma pasta escolhida."))?;
    janela.opener().open_path(p.to_string_lossy(), None::<&str>).map_err(|_| ErroApi::novo("abrir", "Não deu para abrir a pasta."))
}

/// Autoatualização do launcher (plugin updater do Tauri, com assinatura).
#[tauri::command]
async fn atualizar_launcher(janela: AppHandle, aplicar: bool) -> R<Value> {
    use tauri_plugin_updater::UpdaterExt;
    let up = janela.updater().map_err(|e| ErroApi::novo("updater", &e.to_string()))?;
    match up.check().await {
        Ok(Some(u)) => {
            if aplicar {
                u.download_and_install(|_, _| {}, || {}).await.map_err(|e| ErroApi::novo("updater", &e.to_string()))?;
                janela.restart();
            }
            Ok(json!({ "disponivel": true, "versao": u.version }))
        }
        Ok(None) => Ok(json!({ "disponivel": false })),
        Err(e) => Ok(json!({ "disponivel": false, "erro": e.to_string() })),
    }
}

pub fn rodar() {
    tauri::Builder::default()
        .plugin(tauri_plugin_single_instance::init(|app, _args, _cwd| {
            if let Some(j) = app.get_webview_window("principal") {
                let _ = j.unminimize();
                let _ = j.set_focus();
            }
        }))
        .plugin(tauri_plugin_dialog::init())
        .plugin(tauri_plugin_opener::init())
        .plugin(tauri_plugin_process::init())
        .plugin(tauri_plugin_updater::Builder::new().build())
        .setup(|app| {
            let dir = config::dir_dados(app.path().app_local_data_dir()?);
            std::fs::create_dir_all(&dir)?;
            let cfg = Config::carregar(&dir);
            if let Some(p) = cfg.pasta_jogo.as_deref() {
                let _ = atualizador::desfazer_troca_pendente(Path::new(p));
            }
            let sessao = conta::ler_sessao(&dir);
            app.manage(App {
                dir,
                cfg: Mutex::new(cfg),
                sessao: Mutex::new(sessao),
                controle: Mutex::new(None),
                ocupado: AtomicBool::new(false),
            });
            Ok(())
        })
        .invoke_handler(tauri::generate_handler![
            inicio,
            entrar,
            sair,
            situacao,
            ativar_beta,
            discos,
            escolher_pasta,
            info_jogo,
            instalar,
            pausar,
            definir_limite,
            definir_pasta,
            jogar,
            status_servidor,
            noticias,
            abrir_site,
            abrir_pasta_jogo,
            atualizar_launcher
        ])
        .run(tauri::generate_context!())
        .expect("erro ao abrir o launcher");
}
