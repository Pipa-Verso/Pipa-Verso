//! Atualizador em linha de comando, para testes (mesmo código do launcher).
//!
//! pv-atualizador --downloads <url> --pasta <dir> --chave <base64> [--modo instalar|reparar]
//!                [--canal estavel] [--limite-kbps N] [--pausar-em-mb N]
use pipaverso_launcher_lib::atualizador::{self, Controle, Fim, Modo, Pedido};
use std::sync::atomic::Ordering;
use std::sync::Arc;

#[tokio::main]
async fn main() {
    let args: Vec<String> = std::env::args().collect();
    let arg = |n: &str| args.iter().position(|a| a == n).and_then(|i| args.get(i + 1)).cloned();
    let downloads = arg("--downloads").expect("--downloads");
    let pasta = arg("--pasta").expect("--pasta");
    let chave = arg("--chave").expect("--chave");
    let canal = arg("--canal").unwrap_or_else(|| "estavel".into());
    let modo = match arg("--modo").as_deref() {
        Some("reparar") => Modo::Reparar,
        _ => Modo::Instalar,
    };
    let limite: u64 = arg("--limite-kbps").and_then(|x| x.parse().ok()).unwrap_or(0);
    let pausar_mb: Option<u64> = arg("--pausar-em-mb").and_then(|x| x.parse().ok());

    let cli = reqwest::Client::builder()
        .connect_timeout(std::time::Duration::from_secs(10))
        .read_timeout(std::time::Duration::from_secs(10))
        .build()
        .unwrap();
    let chave = match atualizador::chave_publica(&chave) {
        Ok(c) => c,
        Err(e) => {
            println!("RESULTADO erro {} {e}", e.codigo());
            std::process::exit(2)
        }
    };
    let remoto = match atualizador::buscar_remoto(&cli, &downloads, &canal, &chave).await {
        Ok(r) => r,
        Err(e) => {
            println!("RESULTADO erro {} {e}", e.codigo());
            std::process::exit(2)
        }
    };
    println!("manifesto {} assinado OK, {} arquivos", remoto.manifesto.versao, remoto.manifesto.arquivos.len());
    let controle = Arc::new(Controle::default());
    controle.limite_bps.store(limite * 1024, Ordering::Relaxed);
    let c2 = controle.clone();
    let r = atualizador::executar(
        Pedido { cli, remoto: &remoto, pasta: pasta.into(), modo, controle, paralelos: 4 },
        move |p| {
            if let Some(mb) = pausar_mb {
                if p.fase == "baixando" && p.feito >= mb * 1_000_000 {
                    c2.pausar.store(true, Ordering::Relaxed);
                }
            }
            println!(
                "PROGRESSO {} {}/{} {} B/s restante={:?}",
                p.fase, p.feito, p.total, p.velocidade_bps, p.restante_s
            );
        },
        |l| println!("LOG {l}"),
    )
    .await;
    match r {
        Ok(Fim::Pronto { versao, baixados }) => println!("RESULTADO pronto {versao} baixados={baixados}"),
        Ok(Fim::Pausado) => println!("RESULTADO pausado"),
        Err(e) => {
            println!("RESULTADO erro {} {e}", e.codigo());
            std::process::exit(1)
        }
    }
}
