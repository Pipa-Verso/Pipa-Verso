#!/usr/bin/env bash
# Abre o launcher DE VERDADE contra os servidores de teste e tira um print de cada tela.
#   bash fotografar_telas.sh <pasta de trabalho> <site de downloads (saída do empacotar)> <chave pública de teste> <pasta dos prints>
# Precisa do launcher compilado em depuração (cargo build) e do node. Usa as contas/códigos falsos do servidor_simulado.py.
set -euo pipefail
W="$1"; SITE="$2"; CHAVE="$3"; FOTOS="$4"
AQUI="$(cd "$(dirname "$0")" && pwd)"
EXE="$AQUI/../src-tauri/target/debug/pipaverso-launcher.exe"
mkdir -p "$W" "$FOTOS"
MSYS2_ARG_CONV_EXCL='*' reg delete 'HKCU\Software\PipaVerso' /f >/dev/null 2>&1 || true   # sem pasta de jogo lembrada
rm -rf "$W/dados" "$W/jogo"
cdp() { node "$AQUI/cdp.mjs" "$@" || { node "$AQUI/cdp.mjs" eval "document.querySelector('[data-tela]:not([hidden])').dataset.tela+' | '+[...document.querySelectorAll('.aviso:not([hidden]),#instalar-tamanho')].map(e=>e.textContent).join(' | ')"; return 1; } >&2; }
js() { printf '%s' "$1" > "$W/passo.js"; cdp arquivo "$W/passo.js" >/dev/null; }
foto() { cdp eval "document.activeElement&&document.activeElement.blur(),1" >/dev/null; cdp foto "$FOTOS/$1.png"; }

PYTHONIOENCODING=utf-8 python "$AQUI/servidor_simulado.py" --porta 8790 > "$W/simulado.log" 2>&1 & P1=$!
PYTHONIOENCODING=utf-8 python "$AQUI/servidor_downloads.py" --pasta "$SITE" --porta 8791 > "$W/downloads.log" 2>&1 & P2=$!
PV_LAUNCHER_SERVIDOR=http://127.0.0.1:8790 PV_LAUNCHER_DOWNLOADS=http://127.0.0.1:8791 PV_LAUNCHER_SITE=http://127.0.0.1:8790/site \
PV_LAUNCHER_DADOS="$W/dados" PV_LAUNCHER_CHAVE_PUBLICA="$CHAVE" WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333 \
  "$EXE" > "$W/launcher.log" 2>&1 & P3=$!
trap 'kill $P1 $P2 2>/dev/null; taskkill //IM pipaverso-launcher.exe //F >/dev/null 2>&1 || true' EXIT

PREENCHE='const f=(i,v)=>{const e=document.getElementById(i);e.value=v;e.dispatchEvent(new Event("input"))};'
cdp esperar "!document.querySelector('[data-tela=entrar]').hidden && document.fonts.status==='loaded'" 40 >/dev/null
foto 01_entrar
js "(()=>{${PREENCHE}f('email','beta@teste.local');f('senha','errada-123');document.getElementById('btn-entrar').click();return 1})()"
cdp esperar "!document.getElementById('erro-entrar').hidden" 10 >/dev/null; foto 02_entrar_senha_errada
js "(()=>{${PREENCHE}f('email','beta@teste.local');f('senha','senha-teste-123');document.getElementById('btn-entrar').click();return 1})()"
cdp esperar "document.getElementById('instalar-tamanho').textContent.includes('ocupa')" 20 >/dev/null; foto 03_instalar_escolher_pasta
# pasta de jogo dentro da pasta de trabalho (as barras invertidas são montadas no JS)
PASTA_JS="$(cygpath -m "$W/jogo")"
js "(()=>{window.__TAURI__.core.invoke('definir_limite',{kbps:12000});const p=document.getElementById('pasta');p.value='$PASTA_JS'.split('/').join(String.fromCharCode(92));p.dispatchEvent(new Event('change'));return 1})()"
cdp esperar "!document.getElementById('btn-instalar').disabled" 10 >/dev/null
js "(()=>{document.getElementById('btn-instalar').click();return 1})()"
cdp esperar "parseInt(document.getElementById('prog-pct').textContent)>=35" 60 >/dev/null; foto 04_instalar_baixando
js "(()=>{document.getElementById('btn-pausar').click();return 1})()"
cdp esperar "!document.getElementById('btn-retomar').hidden" 10 >/dev/null; foto 05_instalar_pausado
js "(()=>{window.__TAURI__.core.invoke('definir_limite',{kbps:0});document.getElementById('btn-retomar').click();return 1})()"
cdp esperar "!document.querySelector('[data-tela=ativar]').hidden" 90 >/dev/null; foto 06_ativar_beta
CODIGO='const c=(v)=>{const e=document.getElementById("codigo");e.value=v;e.dispatchEvent(new Event("input"));document.getElementById("btn-ativar").click()};'
js "(()=>{${CODIGO}c('pv2222h4tz');return 1})()"
cdp esperar "!document.getElementById('erro-ativar').hidden && !document.getElementById('btn-ativar').disabled" 10 >/dev/null; foto 07_ativar_codigo_invalido
js "(()=>{${CODIGO}c('PV-USAD-OXXX');return 1})()"
cdp esperar "document.getElementById('erro-ativar').textContent.includes('usado')" 10 >/dev/null; foto 08_ativar_codigo_usado
js "(()=>{${CODIGO}c('PV-7KQM-H4TZ');return 1})()"
cdp esperar "document.getElementById('erro-ativar').textContent.includes('aceito')" 10 >/dev/null; foto 09_ativar_aceito
cdp esperar "!document.querySelector('[data-tela=inicio]').hidden && document.getElementById('noticias').children.length>0 && document.querySelector('#servidor-estado .ponto').classList.contains('on')" 15 >/dev/null; foto 10_inicio
js "(()=>{document.getElementById('btn-jogar').click();return 1})()"
cdp esperar "document.getElementById('erro-jogar').textContent.includes('Abrindo')" 10 >/dev/null; foto 11_inicio_jogar_abrindo
echo "jogo recebeu: $(cut -c1-16 "$W/jogo/ultima_abertura.txt")…"
# versão nova no canal → faixa Atualizar
python - "$SITE" <<'EOF'
import json,sys,pathlib
s=pathlib.Path(sys.argv[1]); v=sorted(p.name for p in (s/"versoes").iterdir())[-1]
(s/"canal"/"estavel.json").write_text(json.dumps({"versao":v,"manifesto":f"versoes/{v}/manifesto.json"}),encoding="utf-8")
EOF
js "(()=>{document.querySelector('[data-ir=config]').click();document.querySelector('[data-ir=inicio]').click();return 1})()"
cdp esperar "!document.getElementById('faixa-atualizar').hidden" 15 >/dev/null; foto 12_inicio_atualizar
js "(()=>{document.getElementById('btn-atualizar').click();return 1})()"
cdp esperar "!document.querySelector('[data-tela=inicio]').hidden && document.getElementById('faixa-atualizar').hidden" 60 >/dev/null
js "(()=>{document.querySelector('[data-ir=config]').click();return 1})()"
cdp esperar "!document.querySelector('[data-tela=config]').hidden" 10 >/dev/null; foto 13_configuracoes
rm "$W/jogo/UnityPlayer.dll"
js "(()=>{window.__TAURI__.core.invoke('definir_limite',{kbps:300});document.getElementById('cfg-verificar').click();return 1})()"
cdp esperar "document.getElementById('prog-titulo').textContent.includes('Reparando') && parseInt(document.getElementById('prog-pct').textContent)>=20" 60 >/dev/null; foto 14_verificar_reparando
js "(()=>{window.__TAURI__.core.invoke('definir_limite',{kbps:0});return 1})()"
cdp esperar "document.getElementById('cfg-verificar-txt').textContent.includes('conferidos')" 60 >/dev/null
test -f "$W/jogo/UnityPlayer.dll" && echo "reparo: UnityPlayer.dll voltou"
js "(()=>{document.getElementById('cfg-sair').click();return 1})()"
foto 15_sair_confirmar
js "(()=>{document.getElementById('confirma-sim').click();return 1})()"
cdp esperar "!document.querySelector('[data-tela=entrar]').hidden" 10 >/dev/null
test ! -f "$W/dados/sessao.dpapi" && echo "sair: sessão apagada"
echo "prints em $FOTOS"
