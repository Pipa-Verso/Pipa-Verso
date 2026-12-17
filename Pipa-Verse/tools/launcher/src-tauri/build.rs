// Lê a server key do jogo do arquivo local (ignorado pelo Git) e embute no binário.
// O valor nunca fica no código-fonte nem no repositório.
use std::path::PathBuf;

fn main() {
    let raiz = PathBuf::from(std::env::var("CARGO_MANIFEST_DIR").unwrap());
    let arq = std::env::var("PV_SERVIDOR_JSON").map(PathBuf::from).unwrap_or_else(|_| {
        raiz.join("../../online/unity/Assets/PipaVerse/Resources/Online/servidor.json")
    });
    println!("cargo:rerun-if-changed={}", arq.display());
    println!("cargo:rerun-if-env-changed=PV_SERVIDOR_JSON");
    // o ícone do .exe é embutido pelo tauri-build: refazer quando os ícones mudarem
    println!("cargo:rerun-if-changed=icons");
    println!("cargo:rerun-if-changed=tauri.conf.json");

    let mut chave = String::new();
    let mut url = String::from("https://api.pipa-verso.com");
    match std::fs::read_to_string(&arq) {
        Ok(txt) => {
            let txt = txt.trim_start_matches('\u{feff}');
            if let Ok(v) = serde_json::from_str::<serde_json::Value>(txt) {
                if let Some(k) = v.get("serverKey").and_then(|x| x.as_str()) {
                    chave = k.to_string();
                }
                if let Some(u) = v.get("url").and_then(|x| x.as_str()) {
                    url = u.trim_end_matches('/').to_string();
                }
            }
        }
        Err(_) => println!(
            "cargo:warning=servidor.json não encontrado; o launcher vai sem server key (só serve para o modo de teste)"
        ),
    }
    println!("cargo:rustc-env=PV_SERVER_KEY={chave}");
    println!("cargo:rustc-env=PV_SERVIDOR_PADRAO={url}");

    tauri_build::build()
}
