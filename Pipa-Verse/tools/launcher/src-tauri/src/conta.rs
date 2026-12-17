//! Conta do jogador no servidor (Nakama): login, renovação, RPCs do beta.
//! A senha só passa na chamada de login e nunca é gravada. A sessão (token +
//! refresh_token) fica em disco criptografada pelo DPAPI do Windows.

use base64::Engine;
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use std::path::{Path, PathBuf};
use std::time::{Duration, SystemTime, UNIX_EPOCH};

#[derive(Debug, Clone, Serialize)]
pub struct ErroApi {
    pub erro: String,
    pub mensagem: String,
}

impl ErroApi {
    pub fn novo(erro: &str, mensagem: &str) -> Self {
        ErroApi { erro: erro.into(), mensagem: mensagem.into() }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Sessao {
    pub token: String,
    pub refresh_token: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct Situacao {
    #[serde(default)]
    pub apelido: String,
    #[serde(default)]
    pub email: String,
    #[serde(default)]
    pub email_confirmado: bool,
    #[serde(default)]
    pub beta: bool,
    /// "" ou ausente = qualquer versão
    #[serde(default)]
    pub versao_minima: Option<String>,
    /// false quando o beta foi fechado para todos
    #[serde(default)]
    pub beta_aberto: Option<bool>,
}

/// Mensagens em pt-BR para quando o servidor não manda `mensagem`.
fn mensagem_padrao(erro: &str) -> &'static str {
    match erro {
        "credenciais_invalidas" => "E-mail ou senha errados.",
        "email_nao_confirmado" => "Confirme seu e-mail antes de entrar. O código foi enviado quando você criou a conta.",
        "codigo_invalido" => "Esse código não existe. Confira as letras e tente de novo.",
        "codigo_usado" => "Esse código já foi usado por outra conta.",
        "tentativas_esgotadas" => "Muitas tentativas erradas. Espere uma hora e tente de novo.",
        "beta_fechado" => "O beta está fechado agora. Avisamos quando abrir de novo.",
        "sem_beta" => "Sua conta ainda não tem o código do beta.",
        "conta_revogada" => "Esta conta foi tirada do beta e não pode ativar outro código.",
        "cadastro_pelo_site" => "Crie a conta pelo site do Pipa Verso.",
        "sessao_expirada" => "Sua sessão venceu. Entre de novo.",
        "sem_conexao" => "Sem conexão com o servidor. Confira sua internet.",
        _ => "O servidor recusou o pedido. Tente de novo em instantes.",
    }
}

/// Interpreta qualquer erro do servidor: `{"erro","mensagem"}` do Pipa Verso ou o
/// formato do Nakama (`{"error","code","message"}`), inclusive com o JSON do
/// Pipa Verso dentro de `message`.
pub fn interpretar_erro(status: u16, corpo: &str) -> ErroApi {
    let v: Value = serde_json::from_str(corpo).unwrap_or(Value::Null);
    let pegar = |v: &Value| -> Option<ErroApi> {
        let e = v.get("erro")?.as_str()?;
        let m = v.get("mensagem").and_then(|m| m.as_str()).unwrap_or(mensagem_padrao(e));
        Some(ErroApi::novo(e, m))
    };
    if let Some(e) = pegar(&v) {
        return e;
    }
    for campo in ["message", "error"] {
        if let Some(s) = v.get(campo).and_then(|x| x.as_str()) {
            if let Ok(interno) = serde_json::from_str::<Value>(s) {
                if let Some(e) = pegar(&interno) {
                    return e;
                }
            }
            for slug in ["credenciais_invalidas", "conta_revogada", "email_nao_confirmado", "codigo_invalido", "codigo_usado", "tentativas_esgotadas", "beta_fechado", "sem_beta"] {
                if s.contains(slug) {
                    return ErroApi::novo(slug, mensagem_padrao(slug));
                }
            }
        }
    }
    let code = v.get("code").and_then(|c| c.as_i64()).unwrap_or(-1);
    let slug = match (status, code) {
        (401, _) | (_, 16) | (404, _) | (_, 5) => "credenciais_invalidas",
        (_, 8) | (429, _) => "tentativas_esgotadas",
        _ => "erro_servidor",
    };
    ErroApi::novo(slug, mensagem_padrao(slug))
}

pub struct Cliente {
    pub http: reqwest::Client,
    pub base: String,
    pub server_key: String,
}

impl Cliente {
    pub fn novo(base: &str, server_key: &str) -> Self {
        let http = reqwest::Client::builder()
            .timeout(Duration::from_secs(15))
            .user_agent(concat!("PipaVersoLauncher/", env!("CARGO_PKG_VERSION")))
            .build()
            .expect("cliente http");
        Cliente { http, base: base.trim_end_matches('/').to_string(), server_key: server_key.to_string() }
    }

    async fn tratar(r: Result<reqwest::Response, reqwest::Error>) -> Result<Value, ErroApi> {
        let r = r.map_err(|_| ErroApi::novo("sem_conexao", mensagem_padrao("sem_conexao")))?;
        let st = r.status().as_u16();
        let corpo = r.text().await.unwrap_or_default();
        if (200..300).contains(&st) {
            if corpo.trim().is_empty() {
                return Ok(Value::Null);
            }
            return serde_json::from_str(&corpo).map_err(|_| ErroApi::novo("erro_servidor", "Resposta estranha do servidor."));
        }
        Err(interpretar_erro(st, &corpo))
    }

    pub async fn entrar(&self, email: &str, senha: &str) -> Result<Sessao, ErroApi> {
        let r = self
            .http
            .post(format!("{}/v2/account/authenticate/email?create=false", self.base))
            .basic_auth(&self.server_key, Some(""))
            .json(&json!({ "email": email, "password": senha }))
            .send()
            .await;
        let v = Self::tratar(r).await?;
        sessao_de(&v)
    }

    pub async fn renovar(&self, s: &Sessao) -> Result<Sessao, ErroApi> {
        let r = self
            .http
            .post(format!("{}/v2/account/session/refresh", self.base))
            .basic_auth(&self.server_key, Some(""))
            .json(&json!({ "token": s.refresh_token }))
            .send()
            .await;
        let v = Self::tratar(r).await.map_err(|e| {
            if e.erro == "sem_conexao" { e } else { ErroApi::novo("sessao_expirada", mensagem_padrao("sessao_expirada")) }
        })?;
        sessao_de(&v)
    }

    pub async fn rpc(&self, s: &Sessao, nome: &str, corpo: Value) -> Result<Value, ErroApi> {
        let r = self
            .http
            .post(format!("{}/v2/rpc/{}?unwrap", self.base, nome))
            .bearer_auth(&s.token)
            .json(&corpo)
            .send()
            .await;
        Self::tratar(r).await.map_err(|e| {
            // token recusado numa RPC não é "senha errada": a sessão venceu ou foi revogada
            if e.erro == "credenciais_invalidas" {
                ErroApi::novo("sessao_expirada", mensagem_padrao("sessao_expirada"))
            } else {
                e
            }
        })
    }

    /// Estado do servidor: responde? quanto demora?
    pub async fn saude(&self) -> Option<u64> {
        let t = std::time::Instant::now();
        let r = self.http.get(format!("{}/healthcheck", self.base)).timeout(Duration::from_secs(5)).send().await.ok()?;
        r.status().is_success().then(|| t.elapsed().as_millis() as u64)
    }
}

fn sessao_de(v: &Value) -> Result<Sessao, ErroApi> {
    let token = v.get("token").and_then(|x| x.as_str());
    let refresh = v.get("refresh_token").and_then(|x| x.as_str());
    match (token, refresh) {
        (Some(t), Some(r)) => Ok(Sessao { token: t.into(), refresh_token: r.into() }),
        _ => Err(ErroApi::novo("erro_servidor", "O servidor não devolveu a sessão.")),
    }
}

/// Segundos até o token vencer (lê o `exp` do JWT, sem conferir assinatura:
/// quem confere é o servidor).
pub fn segundos_restantes(jwt: &str) -> i64 {
    let exp = jwt
        .split('.')
        .nth(1)
        .and_then(|p| base64::engine::general_purpose::URL_SAFE_NO_PAD.decode(p.trim_end_matches('=')).ok())
        .and_then(|b| serde_json::from_slice::<Value>(&b).ok())
        .and_then(|v| v.get("exp").and_then(|e| e.as_i64()))
        .unwrap_or(0);
    let agora = SystemTime::now().duration_since(UNIX_EPOCH).map(|d| d.as_secs() as i64).unwrap_or(0);
    exp - agora
}

// ------------------------------------------------------------------ disco

pub fn arquivo_sessao(dir: &Path) -> PathBuf {
    dir.join("sessao.dpapi")
}

pub fn gravar_sessao(dir: &Path, s: &Sessao) -> std::io::Result<()> {
    let claro = serde_json::to_vec(s).unwrap();
    let cifrado = crate::sistema::proteger(&claro)
        .ok_or_else(|| std::io::Error::other("DPAPI recusou"))?;
    std::fs::create_dir_all(dir)?;
    std::fs::write(arquivo_sessao(dir), cifrado)
}

pub fn ler_sessao(dir: &Path) -> Option<Sessao> {
    let c = std::fs::read(arquivo_sessao(dir)).ok()?;
    let claro = crate::sistema::desproteger(&c)?;
    serde_json::from_slice(&claro).ok()
}

pub fn apagar_sessao(dir: &Path) {
    let _ = std::fs::remove_file(arquivo_sessao(dir));
}

#[cfg(test)]
mod testes {
    use super::*;

    #[test]
    fn erro_do_pipaverso_direto() {
        let e = interpretar_erro(400, r#"{"erro":"codigo_usado","mensagem":"Já usado."}"#);
        assert_eq!(e.erro, "codigo_usado");
        assert_eq!(e.mensagem, "Já usado.");
    }

    #[test]
    fn erro_dentro_do_nakama() {
        let e = interpretar_erro(400, r#"{"error":"x","code":3,"message":"{\"erro\":\"beta_fechado\",\"mensagem\":\"Fechado.\"}"}"#);
        assert_eq!(e.erro, "beta_fechado");
    }

    #[test]
    fn envelope_do_contrato_final() {
        // formato real do servidor (CONTRATO_BETA.md): JSON do erro como texto dentro de "message"
        let e = interpretar_erro(400, r#"{"code":3,"error":"x","message":"{\"erro\":\"credenciais_invalidas\",\"mensagem\":\"E-mail ou senha incorretos.\"}"}"#);
        assert_eq!(e.erro, "credenciais_invalidas");
        assert_eq!(e.mensagem, "E-mail ou senha incorretos.");
        let e = interpretar_erro(403, r#"{"code":7,"error":"x","message":"{\"erro\":\"conta_revogada\",\"mensagem\":\"Revogada.\"}"}"#);
        assert_eq!(e.erro, "conta_revogada");
    }

    #[test]
    fn senha_errada_do_nakama() {
        let e = interpretar_erro(401, r#"{"error":"Invalid credentials.","code":16,"message":"Invalid credentials."}"#);
        assert_eq!(e.erro, "credenciais_invalidas");
    }

    #[test]
    fn sessao_dpapi_ida_e_volta() {
        let dir = std::env::temp_dir().join(format!("pv_teste_sessao_{}", std::process::id()));
        let s = Sessao { token: "a.b.c".into(), refresh_token: "r".into() };
        gravar_sessao(&dir, &s).unwrap();
        let bruto = std::fs::read(arquivo_sessao(&dir)).unwrap();
        assert!(!String::from_utf8_lossy(&bruto).contains("a.b.c"), "sessão gravada em texto claro");
        let lida = ler_sessao(&dir).unwrap();
        assert_eq!(lida.token, "a.b.c");
        let _ = std::fs::remove_dir_all(&dir);
    }
}
