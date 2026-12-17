#!/bin/bash
# P04_TORNOZELO_JOGADOR (25/11, ordem do coordenador). Uso: bash vaga_v5g.sh — quem chama pega .trava_unity + .trava_codigo ("P04 — V5g — hora").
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
LOGF="$M/rodada2.log"; [ "${ENSAIO:-0}" = 1 ] && { mkdir -p "$W/ensaio_v5e_tmp"; LOGF="$W/ensaio_v5e_tmp/tzj.log"; : > "$LOGF"; }
log() { echo "$(date +%H:%M:%S) [tzj] $*" | tee -a "$LOGF"; }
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
  C="${ENSAIO_CASO:-fora}"; S="$W/ensaio_v5e_tmp/Scripts_tzj_$(date +%H%M%S)"; mkdir -p "$S"; cp "$D/Assets/PipaVerse/Scripts/PesNoChao.cs" "$S/"
  ping() { echo play=False; }; compilando() { echo compilando=False; }; reiniciar() { log "ensaio: reiniciar"; }
  compilar() { [ "$C" = erro_cs ] && { log "compilar: ERRO CS (ensaio)"; return 1; }; log "ensaio: compilou 0 erros"; }
  play() { log "ensaio: Play $1"; [ "$C" = teto ] && sleep 600
    python -I - "$M/tzj_$1.csv" "$1" "$C" <<'PY'
import sys
f, fase, caso = sys.argv[1], sys.argv[2], sys.argv[3]
with open(f, "w", encoding="utf-8") as fo:
    fo.write("clipe;t;pe;tz_antes;tz_depois;joelho_antes;joelho_depois;quadril_antes;quadril_depois;fundo_antes;fundo_depois\n")
    for c, pico in (("pipa_parado", 45 if caso != "dentro" else 15), ("puxar_linha", 52 if caso != "dentro" else 18), ("andar", 12)):
        for i in range(30):
            a = pico * i / 29; d = min(a, 19) if (fase == "tzj_depois" and caso == "fora") else a
            fo.write(f"{c};{i/30:.3f};E;{a:.2f};{d:.2f};20.0;20.0;10.0;10.0;0.000;{-0.003 if d < a else 0.0:.3f}\n")
PY
    return 0; }
  desfazer_tzj() { log "ensaio: DESFARIA patchtzj"; touch "$W/ensaio_v5e_tmp/desfeito_patchtzj"; }
fi
[ "${ENSAIO:-0}" = 1 ] || { [ -d "$T/.trava_unity" ] && [ -d "$T/.trava_codigo" ] || { log "sem as travas"; exit 2; }; }
[ "${ENSAIO:-0}" = 1 ] && M="$W/ensaio_v5e_tmp"
rm -f "$M/v5g_ficou"
[ "${ENSAIO:-0}" = 1 ] || desfazer_tzj() { fora_do_play "desfazer TORNOZELO_JOGADOR" || return 1; python -I patchtzj/aplicarTzJogador.py --desfazer >> "$LOGF" 2>&1; log "TORNOZELO_JOGADOR desfeito"; touch "$M/v5g_desfeito_patchtzj"; }
log "md5 antes PesNoChao (jogador): $(md5sum "$S/PesNoChao.cs" | cut -c1-8)"
item_tzj() {
  reiniciar || return 6; play tzj_antes; local rc=$?; [ $rc -eq 0 ] || { log "tzj: Play antes parou ($rc) — item abandonado, nada aplicado"; return 0; }
  local ra; ra=$(P04_MEDIDAS="$M" python -I "$B/julga_tzj.py" antes tzj_antes 2>&1); echo "$ra" >> "$LOGF"; log "tzj antes: $(echo "$ra" | grep -aE 'MEDIU|VEREDITO|ABORTA' | paste -sd' ' -)"
  echo "$ra" | grep -q "DENTRO DA LEI" && { log "tzj: medido, DENTRO da LEI — nada aplicado (item fechado)"; echo "tzj_dentro" >> "$M/v5g_ficou"; return 0; }
  echo "$ra" | grep -q "FORA DA LEI" || { log "tzj: sem medida — nada aplicado"; return 0; }
  fora_do_play "aplicar TORNOZELO_JOGADOR" || return 1; touch "$M/v5g_aplicado_patchtzj"
  local CP=(); [ "${ENSAIO:-0}" = 1 ] && CP=(--copia "$S"); python -I patchtzj/aplicarTzJogador.py "${CP[@]}" >> "$LOGF" 2>&1 || { log "tzj: falhou ao aplicar"; return 0; }
  reiniciar || { desfazer_tzj; return 6; }; compilar "$S/PesNoChao.cs" || { log "tzj: sem compilação provada — DESFAÇO"; desfazer_tzj; return 0; }
  play tzj_depois; rc=$?
  local rd; rd=$(P04_MEDIDAS="$M" python -I "$B/julga_tzj.py" depois tzj_depois 2>&1); echo "$rd" >> "$LOGF"; log "tzj depois: $(echo "$rd" | grep -aE 'MEDIU|VEREDITO|ABORTA' | paste -sd' ' -)"
  if [ $rc -eq 0 ] && echo "$rd" | grep -q "VEREDITO: PASSA"; then log "tzj: FICA"; echo tzj >> "$M/v5g_ficou"; else log "tzj: não provou — DESFAÇO"; desfazer_tzj; fi; }
rodar_item() { local nome=$1 teto=$2 dir=$3; ITEM=$nome; export ITEM; log "== item $nome (teto ${teto} s)"
  rm -f "$M/v5g_aplicado_$dir" "$M/v5g_desfeito_$dir"
  ( "item_$nome" ) & local pid=$! t0=$SECONDS
  while kill -0 $pid 2>/dev/null; do [ $((SECONDS - t0)) -ge "$teto" ] && { log "$nome: TETO de ${teto} s — abandono o item"; matar_arvore $pid
      [ -e "$M/v5g_aplicado_$dir" ] && [ ! -e "$M/v5g_desfeito_$dir" ] && ! grep -qx "$nome" "$M/v5g_ficou" 2>/dev/null && { desfazer_tzj; }; break; }; sleep 2; done
  wait $pid 2>/dev/null; log "== fim do item $nome"; }
rodar_item tzj "${TETO_TZJ:-480}" patchtzj
log "ficou: $(paste -sd' ' "$M/v5g_ficou" 2>/dev/null || echo nada)"
log "md5 fim PesNoChao (jogador): $(md5sum "$S/PesNoChao.cs" | cut -c1-8)"
log "TORNOZELO_JOGADOR terminado"
