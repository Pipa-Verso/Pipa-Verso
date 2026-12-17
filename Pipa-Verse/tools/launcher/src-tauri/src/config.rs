//! Configuração do launcher (%LOCALAPPDATA%\com.pipaverso.launcher\config.json).
//!
//! Modo de teste: variáveis de ambiente trocam os endereços sem mexer no arquivo.
//!   PV_LAUNCHER_SERVIDOR   base do Nakama (ex.: http://127.0.0.1:8790)
//!   PV_LAUNCHER_DOWNLOADS  base dos downloads (ex.: http://127.0.0.1:8791)
//!   PV_LAUNCHER_SITE       site da conta (criar conta / esqueci a senha)
//!   PV_LAUNCHER_DADOS      pasta dos dados do launcher (sessão, config)
//!   PV_LAUNCHER_CHAVE_PUBLICA  chave Ed25519 do manifesto (só em build de depuração)

use serde::{Deserialize, Serialize};
use std::path::{Path, PathBuf};

pub const CHAVE_PUBLICA_MANIFESTO: &str = include_str!("../chaves/manifesto_ed25519.pub");
pub const SERVER_KEY: &str = env!("PV_SERVER_KEY");
pub const SERVIDOR_PADRAO: &str = env!("PV_SERVIDOR_PADRAO");

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(default)]
pub struct Config {
    pub servidor: String,
    pub downloads: String,
    pub canal: String,
    pub site_conta: String,
    pub site_senha: String,
    pub pasta_jogo: Option<String>,
    /// e-mail do último login (o conta_situacao não devolve o e-mail)
    pub email_conta: Option<String>,
    /// limite de download em KB/s; 0 = sem limite
    pub limite_kbps: u64,
}

impl Default for Config {
    fn default() -> Self {
        Config {
            servidor: SERVIDOR_PADRAO.into(),
            downloads: "https://downloads.pipa-verso.com".into(),
            canal: "estavel".into(),
            site_conta: "https://pipa-verso.com/conta".into(),
            site_senha: "https://pipa-verso.com/conta/esqueci-a-senha".into(),
            pasta_jogo: None,
            email_conta: None,
            limite_kbps: 0,
        }
    }
}

impl Config {
    pub fn carregar(dir: &Path) -> Config {
        let mut c: Config = std::fs::read(dir.join("config.json"))
            .ok()
            .and_then(|t| serde_json::from_slice(&t).ok())
            .unwrap_or_default();
        if c.pasta_jogo.is_none() {
            c.pasta_jogo = crate::sistema::pasta_jogo_registrada();
        }
        c
    }

    pub fn gravar(&self, dir: &Path) {
        let _ = std::fs::create_dir_all(dir);
        let _ = std::fs::write(dir.join("config.json"), serde_json::to_vec_pretty(self).unwrap());
    }

    /// Endereços efetivos (variáveis de ambiente do modo de teste por cima).
    pub fn servidor_efetivo(&self) -> String {
        std::env::var("PV_LAUNCHER_SERVIDOR").unwrap_or_else(|_| self.servidor.clone())
    }
    pub fn downloads_efetivo(&self) -> String {
        std::env::var("PV_LAUNCHER_DOWNLOADS").unwrap_or_else(|_| self.downloads.clone())
    }
    pub fn site_efetivo(&self, senha: bool) -> String {
        match std::env::var("PV_LAUNCHER_SITE") {
            Ok(s) => format!("{}{}", s.trim_end_matches('/'), if senha { "/conta/esqueci-a-senha" } else { "/conta" }),
            Err(_) => if senha { self.site_senha.clone() } else { self.site_conta.clone() },
        }
    }
}

pub fn modo_teste() -> bool {
    std::env::var("PV_LAUNCHER_SERVIDOR").is_ok() || std::env::var("PV_LAUNCHER_DOWNLOADS").is_ok()
}

pub fn chave_publica() -> String {
    if cfg!(debug_assertions) {
        if let Ok(k) = std::env::var("PV_LAUNCHER_CHAVE_PUBLICA") {
            return k;
        }
    }
    CHAVE_PUBLICA_MANIFESTO.trim().to_string()
}

pub fn dir_dados(padrao: PathBuf) -> PathBuf {
    std::env::var("PV_LAUNCHER_DADOS").map(PathBuf::from).unwrap_or(padrao)
}

/// Compara versões "1.2.10" > "1.2.9".
pub fn versao_menor(a: &str, b: &str) -> bool {
    let p = |s: &str| -> Vec<u64> { s.split(['.', '-']).map(|x| x.parse().unwrap_or(0)).collect() };
    p(a) < p(b)
}
