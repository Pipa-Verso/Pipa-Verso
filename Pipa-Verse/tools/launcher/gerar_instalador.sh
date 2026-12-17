#!/usr/bin/env bash
# Gera o PipaVerso_Instalador.exe (NSIS, por usuário, sem administrador) e o JSON da autoatualização.
#   bash tools/launcher/gerar_instalador.sh [url base dos downloads]
# Saída em tools/launcher/saida/ (ignorada pelo Git):
#   PipaVerso_Instalador.exe            instalador para o site
#   launcher/estavel.json               manifesto do plugin updater do Tauri (vai em <downloads>/launcher/estavel.json)
#   launcher/PipaVerso_<versao>_x64-setup.exe(.sig)  pacote assinado que o updater baixa
# A chave privada do updater fica em tools/online/segredos/launcher_updater.key e só entra pela variável de ambiente.
set -euo pipefail
AQUI="$(cd "$(dirname "$0")" && pwd)"
BASE="${1:-https://downloads.pipa-verso.com}"
SEGREDOS="$AQUI/../online/segredos"
[ -f "$SEGREDOS/launcher_updater.key" ] || { echo "falta $SEGREDOS/launcher_updater.key"; exit 1; }
export PATH="$HOME/.cargo/bin:$PATH"
cd "$AQUI"
[ -d node_modules ] || npm install --silent
TAURI_SIGNING_PRIVATE_KEY="$(cat "$SEGREDOS/launcher_updater.key")" TAURI_SIGNING_PRIVATE_KEY_PASSWORD="" \
  npx tauri build --bundles nsis
VERSAO="$(node -p 'require("./src-tauri/tauri.conf.json").version')"
NSIS="src-tauri/target/release/bundle/nsis"
SETUP="$NSIS/PipaVerso_${VERSAO}_x64-setup.exe"
mkdir -p saida/launcher
cp "$SETUP" saida/PipaVerso_Instalador.exe
cp "$SETUP" "$SETUP.sig" saida/launcher/
SETUP_NOME="$(basename "$SETUP")" SIG="$(cat "$SETUP.sig")" VERSAO="$VERSAO" BASE="$BASE" node -e '
const fs=require("fs");
fs.writeFileSync("saida/launcher/estavel.json", JSON.stringify({
  version: process.env.VERSAO,
  notes: "Launcher do Pipa Verso " + process.env.VERSAO,
  pub_date: new Date().toISOString(),
  platforms: { "windows-x86_64": { signature: process.env.SIG, url: process.env.BASE + "/launcher/" + process.env.SETUP_NOME } }
}, null, 1));'
ls -la saida/PipaVerso_Instalador.exe saida/launcher
