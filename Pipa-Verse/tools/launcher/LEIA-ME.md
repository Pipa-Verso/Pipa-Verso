# Launcher do Pipa Verso (Tauri 2)

Entra na conta, instala/atualiza o jogo conferindo assinatura e SHA-256, ativa o código do beta e abre o jogo com
bilhete de uso único. Contrato com o servidor: `tools/online/CONTRATO_BETA.md`. Plano: `PipaVerse_Plano_Beta.html`
(etapas 5 e 6).

| Parte | Onde |
|---|---|
| Telas (HTML/CSS/JS, sem framework) | `ui/` |
| Conta: login, renovação, RPCs, erros do Nakama | `src-tauri/src/conta.rs` |
| Atualizador do jogo | `src-tauri/src/atualizador.rs` |
| DPAPI, discos, registro | `src-tauri/src/sistema.rs` |
| Configuração e modo de teste | `src-tauri/src/config.rs` |
| Gancho do desinstalador (pergunta se apaga o jogo) | `src-tauri/nsis/ganchos.nsh` |
| Empacotar uma build do jogo | `tools/distribuicao/empacotar.py` |

## Segurança

- Sessão (token + refresh) gravada em `%LOCALAPPDATA%\com.pipaverso.launcher\sessao.dpapi`, criptografada pelo DPAPI do
  Windows. A senha nunca é gravada.
- Server key: lida em tempo de build de `tools/online/unity/Assets/PipaVerse/Resources/Online/servidor.json` (ignorado
  pelo Git) pelo `build.rs`.
- Manifesto do jogo assinado com Ed25519; o launcher só embute a chave pública (`src-tauri/chaves/manifesto_ed25519.pub`).
  A privada fica em `tools/online/segredos/manifesto_ed25519.key`.
- Autoatualização do launcher: plugin updater do Tauri; chave pública em `tauri.conf.json`, privada em
  `tools/online/segredos/launcher_updater.key`.

## Distribuição (downloads.pipa-verso.com)

```
python tools/distribuicao/empacotar.py build --entrada <build do jogo> --saida <pasta> --versao 0.1.0 --comprimir
```
Sobe para o R2 o conteúdo de `<pasta>`: `canal/estavel.json` (aponta a versão), `versoes/<v>/manifesto.json(.sig)` e
`objetos/<aa>/<sha256>[.gz]` (por conteúdo: numa versão nova só sobem os arquivos que mudaram).
Notícias da tela Início: `noticias/beta.json` = `[{"data":"AAAA-MM-DD","titulo":"…","texto":"…"}]`.

Instalador e autoatualização: `bash tools/launcher/gerar_instalador.sh` → `saida/PipaVerso_Instalador.exe` e
`saida/launcher/` (sobe em `<downloads>/launcher/`).

## Modo de teste

Variáveis de ambiente trocam os endereços (o rodapé do launcher mostra "modo de teste"):

| Variável | Para quê |
|---|---|
| `PV_LAUNCHER_SERVIDOR` | Nakama (ex.: `http://127.0.0.1:8790` do simulado) |
| `PV_LAUNCHER_DOWNLOADS` | downloads (ex.: `http://127.0.0.1:8791`) |
| `PV_LAUNCHER_SITE` | site de criar conta / esqueci a senha |
| `PV_LAUNCHER_DADOS` | pasta da sessão e da configuração |
| `PV_LAUNCHER_CHAVE_PUBLICA` | chave Ed25519 de teste (só no build de depuração) |

Servidores locais em `teste/`:
- `servidor_simulado.py` imita o Nakama e as rotas do beta (contas e códigos falsos na docstring).
- `servidor_downloads.py` é um http.server com Range e falhas de propósito (`--cortar`, `--corromper`, `--sumir`).
- `testar_atualizador.py` (com `cargo build --example pv-atualizador`) roda 10 casos do atualizador com uma build falsa (cortes, processo morto, pausa, hash errado,
  assinatura errada, manifesto adulterado, reparo, atualização, falha no meio, http.server puro).
- `fotografar_telas.sh` abre o launcher de verdade e tira um print de cada tela (via `cdp.mjs`).

O jogo recebe `--bilhete=<bilhete>` e troca em `POST <api>/publico/bilhete_trocar`.
