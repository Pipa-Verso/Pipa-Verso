#!/bin/bash
# P04_V5g (25/11, ordem do coordenador). Uso: bash vaga_v5g.sh — quem chama pega .trava_unity + .trava_codigo ("P04 — V5g — hora").
# Ordem invertida para garantir resultado: DESLIZE (patch 15, teto 8 min) -> BANCO (patch 12h = 12 v2 sobre a base pós-devolução, com AssentoNpc,
# + despejo pelo lugar real, 10 min) -> CADEIRA (13b, 10 min). Todos aplicam sobre o disco DEPOIS da P04_DEVOLVER (md5 conferidos na entrada).
# Cada item roda num processo próprio com teto próprio; estourou -> a ÁRVORE inteira de processos do item é morta (conferida com ps), o patch dele
# é desfeito (play=False conferido antes) e o PRÓXIMO item começa. Erro de compilação, Play que não abre (rodada9 sai 10) ou cidade que não carrega
# (11) também levam ao próximo item. Nada de "1ª tentativa": um item nunca mexe nos arquivos de outro.
# Toda gravação/remoção de .cs em Assets passa por fora_do_play(). Compilar só com o editor ABERTO, conferindo compilando=False, a dll mais nova que o
# arquivo aplicado mais recente e 0 "error CS" no Editor.log desde o pedido (V5f 14:03: o "ERRO de compilação" era o editor FECHADO).
# No fim, se NADA ficou provado: devolver_head.py (só os trechos do P04) + compilação 0 erros. ENSAIO=1 + ENSAIO_CASO: dublês, nada toca no Unity/Assets.
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; B="$W/bancos"; T="D:/Pipa Verse/Pipa-Verse/tools"
D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"; cd "$W"
LOGF="$M/rodada2.log"; [ "${ENSAIO:-0}" = 1 ] && { mkdir -p "$W/ensaio_v5e_tmp"; LOGF="$W/ensaio_v5e_tmp/v5g.log"; : > "$LOGF"; }
log() { echo "$(date +%H:%M:%S) [v5g] $*" | tee -a "$LOGF"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]*' | head -1; }
compilando() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'compilando=[A-Za-z]*' | head -1; }
pid_projeto() { local p; p=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "PipaVerse-Unity63" | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$p" ] && echo "$p"; }
fora_do_play() { local p; p=$(ping); if [ "$p" = "play=True" ]; then log "ABORTA o passo ($1): editor em Play — nada é gravado em Assets"; return 1; fi; log "gravação em Assets ($1) com ${p:-editor fechado}"; }
descendentes() { local raiz=$1 f; for f in $(ps -ef 2>/dev/null | awk -v p="$raiz" '$3==p{print $2}'); do echo "$f"; descendentes "$f"; done; }
matar_arvore() { local raiz=$1 todos; todos="$(descendentes "$raiz") $raiz"; kill $todos 2>/dev/null; sleep 2; kill -9 $todos 2>/dev/null
  local vivos=0 p; for p in $todos; do ps -p "$p" >/dev/null 2>&1 && vivos=$((vivos+1)); done; log "árvore do item morta ($(echo $todos | wc -w) processos; vivos depois: $vivos)"; }
reiniciar() {
  log "reiniciando o editor"
  ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 )
  for i in $(seq 1 12); do pid_projeto >/dev/null || break; sleep 5; done
  local pid; pid=$(pid_projeto)
  if [ -n "$pid" ]; then log "editor não fechou em 60 s: encerro só o processo do projeto (PID $pid)"; taskkill //PID "$pid" >/dev/null 2>&1
    for i in $(seq 1 6); do pid_projeto >/dev/null || break; sleep 5; done
    pid_projeto >/dev/null && { taskkill //F //PID "$pid" >/dev/null 2>&1; sleep 10; }
    pid_projeto >/dev/null && { log "editor do projeto ainda de pé"; return 6; }; fi
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break; sleep 10; done
  [ "$(ping)" = "play=False" ] || { log "editor não respondeu"; return 6; }
  for i in $(seq 1 24); do [ "$(compilando)" = "compilando=False" ] && break; sleep 5; done   # a compilação da abertura TERMINA antes de seguir
  log "editor de pé ($(compilando))"; }
compilar() { local ref="$1" L0; L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log")
  [ "$(ping)" = "play=False" ] || { log "compilar: editor fechado ou em Play — não dá para provar a compilação"; return 1; }
  ( cd "$T" && timeout 100 bash rs.sh compilar_agora.cs 60 >/dev/null 2>&1 )
  for i in $(seq 1 30); do [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$ref" ] && [ "$(compilando)" = "compilando=False" ] && break; sleep 5; done
  local erros; erros=$(tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -a "error CS" | head -2)
  [ -n "$erros" ] && { log "compilar: ERRO CS: ${erros:0:240}"; return 1; }
  [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$ref" ] || { log "compilar: a dll não ficou mais nova que $(basename "$ref") em 150 s"; return 1; }
  log "compilou 0 erros (dll mais nova que $(basename "$ref"))"; }
play() { bash rodada9.sh "$1"; local rc=$?
  if [ $rc -eq 3 ] || [ $rc -eq 8 ]; then log "$1: memória — reinicio e repito uma vez (LEI)"; reiniciar || return 6; bash rodada9.sh "$1"; rc=$?; fi; return $rc; }
desfazer() { local dir="$1"; fora_do_play "desfazer $dir" || return 1
  if [ "$dir" = patch12 ]; then python -I patch12h/aplicar12h.py --desfazer >> "$LOGF" 2>&1 || log "patch 12h: desfazer FALHOU"
  else ( cd "$dir/antes" && find . -name "*.cs" | while read -r f; do cp "$f" "$S/$f"; done ); fi
  [ "$dir" = patch13b ] && { rm -f "$S/Mundo/CadeiraConferida.cs" "$S/Mundo/CadeiraConferida.cs.meta"; log "13b: CadeiraConferida.cs apagado"; }
  [ "$dir" = patch15 ] && [ -f patch15/antes/Personagem.cs ] && cp patch15/antes/Personagem.cs "$S/Personagem.cs"
  log "desfeito ($dir)"; touch "$M/v5g_desfeito_$dir"; }
# ---------------------------------------------------------------- dublês do ensaio
if [ "${ENSAIO:-0}" = 1 ]; then
  C="${ENSAIO_CASO:-hoje}"; S="$W/ensaio_v5e_tmp/Scripts_v5g_$(date +%H%M%S)"; mkdir -p "$S"
  cp -r "$(ls -d "$W"/ens_head_*/Scripts | tail -1)"/. "$S"/; rm -f "$S/_apagar.txt"; cp "$D/Assets/PipaVerse/Scripts/Personagem.cs" "$S/"   # a base pós-devolução
  ping() { echo play=False; }; compilando() { echo compilando=False; }
  reiniciar() { [ "$C" = hoje ] && [ "${NR:-0}" = 0 ] && { NR=1; log "editor não fechou em 60 s: encerro só o processo do projeto (PID 16340)"; }; log "ensaio: reiniciar"; }
  compilar() { [ "$C" = hoje ] && [ "$ITEM" = banco ] && { log "compilar: ERRO CS: error CS2001: Source file ... could not be found"; return 1; }; log "ensaio: compilou 0 erros"; }
  play() { log "ensaio: Play $1"
    case "$C:$1" in
      hoje:deslize_antes) log "PLAY NÃO ABRIU em 90 s (vivo play=False compilando=False)"; return 10;;
      teto:*) sleep 600;;
      *:cadeira) return 0;;
    esac; return 0; }
  desfazer() { log "ensaio: DESFARIA $1"; touch "$W/ensaio_v5e_tmp/desfeito_$1"; }
  rm -f "$W"/ensaio_v5e_tmp/desfeito_*
fi
# ---------------------------------------------------------------- itens
[ "${ENSAIO:-0}" = 1 ] || { [ -d "$T/.trava_unity" ] && [ -d "$T/.trava_codigo" ] || { log "sem as travas"; exit 2; }; }
for f in Avatar/PesNoChaoNpc.cs Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Morador.cs Personagem.cs; do log "md5 antes $f: $(md5sum "$S/$f" 2>/dev/null | cut -c1-8)"; done
# 25/11: os patches foram refeitos sobre a base DEPOIS da P04_DEVOLVER — o disco tem de estar nela (md5), senão a vaga para com motivo
if [ "${ENSAIO:-0}" != 1 ]; then
  base_ok=1; for par in "Avatar/PesNoChaoNpc.cs ee2fb87d" "Mundo/AgendaNpc.cs ce78ea93" "GTA4/Populacao/OcupanteCenario.cs da6fc789" "Mundo/LugaresCidade.cs 1be8ae71"; do
    set -- $par; m=$(md5sum "$S/$1" | cut -c1-8); [ "$m" = "$2" ] || { log "disco FORA da base pós-devolução: $1 md5 $m ≠ $2"; base_ok=0; }; done
  [ -e "$S/Mundo/AssentoNpc.cs" ] && { log "disco FORA da base: AssentoNpc.cs ainda existe"; base_ok=0; }
  [ $base_ok = 1 ] || { log "a P04_DEVOLVER não foi feita — a V5g não começa"; exit 3; }
  log "disco na base pós-devolução (md5 conferidos)"
fi
FICOU=""
item_deslize() {
  reiniciar || return 6; play deslize_antes; local rc=$?; [ $rc -eq 0 ] || { log "deslize: Play antes parou ($rc) — item abandonado, nada aplicado"; return 0; }
  local k; k=$(python -I patch15/ajusta15.py v5g_deslize_antes 2>&1 | tee -a "$LOGF" | grep -o "NAT_POR_HUMANSCALE = [0-9.]*" | cut -d' ' -f3)
  log "deslize antes: $(python -I "$B/julga_deslizar.py" v5g_deslize_antes 2>&1 | grep -a MEDIU) | k = ${k:-ABORTOU}"
  [ -n "$k" ] || { log "deslize: sem constante — patch 15 NÃO entra"; return 0; }
  fora_do_play "aplicar 15" || return 1; mkdir -p patch15/antes; cp "$S/Personagem.cs" patch15/antes/Personagem.cs; touch "$M/v5g_aplicado_patch15"
  P04_ALVO="$S/Personagem.cs" python -I patch15/aplicar15.py "$k" >> "$LOGF" 2>&1 || { log "patch 15: falhou ao aplicar"; desfazer patch15; return 0; }
  reiniciar || { desfazer patch15; return 6; }; compilar "$S/Personagem.cs" || { log "deslize: sem compilação provada — DESFAÇO"; desfazer patch15; return 0; }
  play deslize_depois; rc=$?
  local d; d=$(python -I "$B/julga_deslizar.py" v5g_deslize_depois 2>&1 | grep -aE "MEDIU|ABORTA"); log "deslize depois: $d"
  if [ $rc -eq 0 ] && echo "$d" | grep -q "> 2 cm: 0 "; then log "deslize: FICA"; echo deslize >> "$M/v5g_ficou"; else log "deslize: não provou — DESFAÇO"; desfazer patch15; fi; }
item_banco() {
  fora_do_play "aplicar 12 v2" || return 1; touch "$M/v5g_aplicado_patch12"
  local CP=(); [ "${ENSAIO:-0}" = 1 ] && CP=(--copia "$S"); python -I patch12h/aplicar12h.py "${CP[@]}" >> "$LOGF" 2>&1 || { log "patch 12h: falhou ao aplicar (disco fora da base?)"; rm -f "$M/v5g_aplicado_patch12"; return 0; }
  reiniciar || { desfazer patch12; return 6; }; compilar "$S/Mundo/AssentoNpc.cs" || { log "banco: sem compilação provada — DESFAÇO"; desfazer patch12; return 0; }
  play banco; local rc=$? j=""
  for bn in Banco_passeio_012 Banco_027 Banco_alameda_18; do local r; r=$(python -I "$B/julga_banco.py" v5g_banco "$bn" 2>&1); log "banco $bn: $(echo "$r" | paste -sd' ' - | cut -c1-400)"; j="$j$(echo "$r" | grep -o 'VEREDITO: [0-9]*/[0-9]*') "; done
  if [ $rc -eq 0 ] && python -I -c "import re,sys; v=re.findall(r'(\d+)/(\d+)', sys.argv[1]); sys.exit(0 if v and all(a==b and int(b)>0 for a,b in v) else 1)" "$j"; then log "banco: FICA ($j)"; echo banco >> "$M/v5g_ficou"
  else log "banco: não provou ($j) — DESFAÇO"; desfazer patch12; fi; }
item_cadeira() {
  fora_do_play "aplicar 13b" || return 1; touch "$M/v5g_aplicado_patch13b"
  local CP=(); [ "${ENSAIO:-0}" = 1 ] && CP=(--copia "$S"); python -I patch13b/aplicar13b.py "${CP[@]}" >> "$LOGF" 2>&1 || { log "13b: falhou ao aplicar"; return 0; }
  reiniciar || { desfazer patch13b; return 6; }; compilar "$S/Mundo/CadeiraConferida.cs" || { log "cadeira: sem compilação provada — DESFAÇO"; desfazer patch13b; return 0; }
  play cadeira; local rc=$? r; r=$(python -I "$B/julga_cadeira.py" v5g 2>&1); log "cadeira: $(echo "$r" | paste -sd' ' - | cut -c1-600)"
  if [ $rc -eq 0 ] && echo "$r" | grep -q "MEDIU [1-9]" && ! echo "$r" | grep -q "FALHA\|ABORTA"; then log "cadeira: FICA"; echo cadeira >> "$M/v5g_ficou"
  else log "cadeira: não provou — DESFAÇO"; desfazer patch13b; fi; }
rodar_item() { local nome=$1 teto=$2 dir=$3; ITEM=$nome; export ITEM; log "== item $nome (teto ${teto} s)"
  rm -f "$M/v5g_aplicado_$dir" "$M/v5g_desfeito_$dir"
  ( "item_$nome" ) & local pid=$! t0=$SECONDS
  while kill -0 $pid 2>/dev/null; do [ $((SECONDS - t0)) -ge "$teto" ] && { log "$nome: TETO de ${teto} s — abandono o item"; matar_arvore $pid
      [ -e "$M/v5g_aplicado_$dir" ] && [ ! -e "$M/v5g_desfeito_$dir" ] && ! grep -qx "$nome" "$M/v5g_ficou" 2>/dev/null && desfazer "$dir"; break; }; sleep 2; done
  wait $pid 2>/dev/null; log "== fim do item $nome"; }
[ "${ENSAIO:-0}" = 1 ] && M="$W/ensaio_v5e_tmp"
rm -f "$M/v5g_ficou"
rodar_item deslize "${TETO_DESLIZE:-480}" patch15
rodar_item banco "${TETO_BANCO:-600}" patch12
rodar_item cadeira "${TETO_CADEIRA:-600}" patch13b
FICOU=$(paste -sd' ' "$M/v5g_ficou" 2>/dev/null); log "ficou provado: ${FICOU:-nada}"
if [ -z "$FICOU" ]; then
  if [ "${ENSAIO:-0}" = 1 ]; then log "ensaio: devolveria ao HEAD os trechos do P04 (devolver_head.py --assets) e compilaria"
  else fora_do_play "devolver ao HEAD" && python -I devolver_head.py --assets >> "$LOGF" 2>&1 && { reiniciar; compilar "$S/Morador.cs"; } || log "devolução ao HEAD: FALHOU — ver o log"; fi
fi
for f in Avatar/PesNoChaoNpc.cs Mundo/AssentoNpc.cs Mundo/AgendaNpc.cs Morador.cs Personagem.cs; do log "md5 fim $f: $(md5sum "$S/$f" 2>/dev/null | cut -c1-8)"; done
log "V5g terminada"
