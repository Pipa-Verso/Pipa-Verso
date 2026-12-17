#!/bin/bash
# P04_SOLA (25/11, ordem do coordenador). Uso: bash vaga_v5g.sh — quem chama pega .trava_unity + .trava_codigo ("P04 — V5g — hora").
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
LOGF="$M/rodada2.log"; [ "${ENSAIO:-0}" = 1 ] && { mkdir -p "$W/ensaio_v5e_tmp"; LOGF="$W/ensaio_v5e_tmp/sola.log"; : > "$LOGF"; }
log() { echo "$(date +%H:%M:%S) [sola] $*" | tee -a "$LOGF"; }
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
  C="${ENSAIO_CASO:-feliz}"; S="$W/ensaio_v5e_tmp/Scripts_sola_$(date +%H%M%S)"; mkdir -p "$S"; cp -r "$(ls -d "$W"/ens_head_*/Scripts | tail -1)"/. "$S"/; rm -f "$S/_apagar.txt"
  ping() { echo play=False; }; compilando() { echo compilando=False; }; reiniciar() { log "ensaio: reiniciar"; }
  compilar() { [ "$C" = erro_cs ] && { log "compilar: ERRO CS: error CS0103 (ensaio)"; return 1; }; log "ensaio: compilou 0 erros"; }
  play() { log "ensaio: Play $1"; [ "$C" = sem_play ] && { log "PLAY NÃO ABRIU em 90 s"; return 10; }; [ "$C" = teto ] && sleep 600; [ "$C" = teto_depois ] && [ "$1" = sola_depois ] && sleep 600
    local f="$M/sola_$1_campao.csv"; python -I - "$f" "$1" "$C" <<'PY'
import sys, random
random.seed(2); f, fase, caso = sys.argv[1], sys.argv[2], sys.argv[3]
sobe = 0.016 if (fase == "sola_depois" and caso == "feliz") else 0.0
with open(f, "w", encoding="utf-8") as fo:
    fo.write("t;nome;clipe;folga;chao;y_chao;sola_calcado;tem_pes;raiz_menos_chao\n")
    for n, b in (("Empinador_Clara", -0.017), ("Empinador_Helena", -0.016), ("Empinador_Vitor", -0.016), ("Empinador_Kaique", -0.011), ("Empinador_Caio", -0.015), ("Morador 7", -0.016)):
        for i in range(30): fo.write(f"{i*0.1:.2f};{n};pipa_parado;{b+sobe+random.uniform(-0.002,0.002):.4f};pedra;6.000;0.079;1;0.0\n")
    for i in range(30): fo.write(f"{i*0.1:.2f};Digo;idle_peso;{(0.000 if sobe else 0.016)+random.uniform(-0.002,0.002):.4f};pedra;6.000;0.079;{1 if sobe else 0};0.0\n")
PY
    if [ "$1" = sola_depois ] && [ "$C" = feliz ]; then echo "BIOMECÂNICA (ensaio): humanos 6, com junta fora da LEI 0 | tornozelo -3…19°" > "$M/censo_v5g_$1_campao.txt"
    else echo "BIOMECÂNICA (ensaio): humanos 6, com junta fora da LEI 4 | tornozelo -3…45°" > "$M/censo_v5g_$1_campao.txt"; fi; return 0; }
  desfazer() { log "ensaio: DESFARIA $1"; touch "$W/ensaio_v5e_tmp/desfeito_$1"; }
  rm -f "$W"/ensaio_v5e_tmp/desfeito_*
fi
[ "${ENSAIO:-0}" = 1 ] || { [ -d "$T/.trava_unity" ] && [ -d "$T/.trava_codigo" ] || { log "sem as travas"; exit 2; }; }
log "md5 antes PesNoChaoNpc: $(md5sum "$S/Avatar/PesNoChaoNpc.cs" | cut -c1-8)"
[ "${ENSAIO:-0}" = 1 ] && M="$W/ensaio_v5e_tmp"
rm -f "$M/v5g_ficou"
desfazer_sola() { fora_do_play "desfazer SOLA" || return 1; if [ "${ENSAIO:-0}" = 1 ]; then desfazer patchsola; else python -I patchsola/aplicarSola.py --desfazer >> "$LOGF" 2>&1; log "SOLA desfeita"; fi; touch "$M/v5g_desfeito_patchsola"; }
desfazer_um() { local q=$1; [ -e "$M/v5g_aplicado_patch$q" ] || return 0; fora_do_play "desfazer $q" || return 1
  if [ "${ENSAIO:-0}" = 1 ]; then log "ensaio: DESFARIA patch$q"; touch "$W/ensaio_v5e_tmp/desfeito_patch$q"
  else python -I "patch$q/aplicar$([ $q = tz ] && echo Tz || echo Digo).py" --desfazer >> "$LOGF" 2>&1; log "$q desfeito (só os trechos dele)"; fi; rm -f "$M/v5g_aplicado_patch$q"; }
item_sola() {
  reiniciar || return 6; play sola_antes; local rc=$?; [ $rc -eq 0 ] || { log "sola: Play antes parou ($rc) — item abandonado, nada aplicado"; return 0; }
  cat "$M"/sola_sola_antes_*.csv 2>/dev/null | awk 'NR==1 || !/^t;/' > "$M/sola_sola_antes.csv"
  log "sola antes: $(P04_MEDIDAS="$M" python -I "$B/julga_sola.py" sola_antes 2>&1 | grep -aE 'MEDIU|VEREDITO|ABORTA' | paste -sd' ' -)"
  fora_do_play "aplicar SOLA" || return 1; touch "$M/v5g_aplicado_patchsola"
  local CP=(); [ "${ENSAIO:-0}" = 1 ] && CP=(--copia "$S"); python -I patchsola/aplicarSola.py "${CP[@]}" >> "$LOGF" 2>&1 || { log "SOLA: falhou ao aplicar"; return 0; }
  # TORNOZELO (LEI −35…+20, calculado só nos NPCs) e DIGO (PesNoChaoNpc no visível do Digo): aplicados junto, julgados e desfeitos SEPARADOS
  fora_do_play "aplicar TORNOZELO" && python -I patchtz/aplicarTz.py "${CP[@]}" >> "$LOGF" 2>&1 && touch "$M/v5g_aplicado_patchtz" || log "TORNOZELO: não aplicado"
  [ "${ENSAIO:-0}" = 1 ] && cp "$D/Assets/PipaVerse/Scripts/Avatar/DigoNovoVisual.cs" "$S/Avatar/" 2>/dev/null
  fora_do_play "aplicar DIGO" && python -I patchdigo/aplicarDigo.py "${CP[@]}" >> "$LOGF" 2>&1 && touch "$M/v5g_aplicado_patchdigo" || log "DIGO: não aplicado"
  reiniciar || { desfazer_sola; desfazer_um tz; desfazer_um digo; return 6; }
  compilar "$S/Avatar/DigoNovoVisual.cs" || { log "sem compilação provada — DESFAÇO os três"; desfazer_sola; desfazer_um tz; desfazer_um digo; return 0; }
  play sola_depois; rc=$?
  cat "$M"/sola_sola_depois_*.csv 2>/dev/null | awk 'NR==1 || !/^t;/' > "$M/sola_sola_depois.csv"
  local r; r=$(P04_MEDIDAS="$M" python -I "$B/julga_sola.py" sola_antes sola_depois 2>&1); echo "$r" >> "$LOGF"; log "sola: $(echo "$r" | grep -aE 'MEDIU|VEREDITO|ABORTA' | paste -sd' ' -)"
  local ba bd; ba=$(grep -o 'com junta fora da LEI [0-9]*' "$M/censo_v5g_sola_antes_campao.txt" 2>/dev/null | head -1); bd=$(grep -o 'com junta fora da LEI [0-9]*' "$M/censo_v5g_sola_depois_campao.txt" 2>/dev/null | head -1)
  log "biomecânica antes [$ba] depois [$bd]"
  # SOLA: todos os humanos em pé (menos o Digo, que é o item dele) dentro de ±8 mm
  local semdigo; semdigo=$(echo "$r" | grep -v "^Digo " | grep -c "| FALHA$")
  if [ $rc -eq 0 ] && echo "$r" | grep -q "MEDIU" && [ "$semdigo" = 0 ]; then log "sola: FICA"; echo sola >> "$M/v5g_ficou"; else log "sola: não provou ($semdigo fora) — DESFAÇO"; desfazer_sola; fi
  # TORNOZELO: faixa do tornozelo no censo do Campão dentro de −35…+20 (antes × depois)
  local ta td; ta=$(grep -o 'tornozelo -\?[0-9]*…-\?[0-9]*°' "$M/censo_v5g_sola_antes_campao.txt" 2>/dev/null | head -1); td=$(grep -o 'tornozelo -\?[0-9]*…-\?[0-9]*°' "$M/censo_v5g_sola_depois_campao.txt" 2>/dev/null | head -1)
  log "tornozelo antes [$ta] depois [$td]"
  if [ $rc -eq 0 ] && python -I -c "import re,sys; m=re.search(r'(-?\d+)…(-?\d+)', sys.argv[1]); sys.exit(0 if m and int(m.group(1))>=-35 and int(m.group(2))<=20 else 1)" "$td"; then log "tornozelo: FICA"; echo tornozelo >> "$M/v5g_ficou"; else log "tornozelo: não provou — DESFAÇO"; desfazer_um tz; fi
  # DIGO: a linha do Digo no juiz da sola passa (±8 mm) e o PesNoChaoNpc está nele
  local dg; dg=$(echo "$r" | grep "^Digo "); log "digo: ${dg:-não medido}"
  if [ $rc -eq 0 ] && echo "$dg" | grep -q "PesNoChao sim.*PASSA"; then log "digo: FICA"; echo digo >> "$M/v5g_ficou"; else log "digo: não provou — DESFAÇO"; desfazer_um digo; fi; }
rodar_item() { local nome=$1 teto=$2 dir=$3; ITEM=$nome; export ITEM; log "== item $nome (teto ${teto} s)"
  rm -f "$M/v5g_aplicado_$dir" "$M/v5g_desfeito_$dir"
  ( "item_$nome" ) & local pid=$! t0=$SECONDS
  while kill -0 $pid 2>/dev/null; do [ $((SECONDS - t0)) -ge "$teto" ] && { log "$nome: TETO de ${teto} s — abandono o item"; matar_arvore $pid
      [ "$dir" = patchsola ] && { desfazer_um tz; desfazer_um digo; }; [ -e "$M/v5g_aplicado_$dir" ] && [ ! -e "$M/v5g_desfeito_$dir" ] && ! grep -qx "$nome" "$M/v5g_ficou" 2>/dev/null && { if [ "$dir" = patchsola ]; then desfazer_sola; desfazer_um tz; desfazer_um digo; else desfazer "$dir"; fi; }; break; }; sleep 2; done
  wait $pid 2>/dev/null; log "== fim do item $nome"; }
rodar_item sola "${TETO_SOLA:-720}" patchsola
log "ficou provado: $(paste -sd' ' "$M/v5g_ficou" 2>/dev/null || echo nada)"
log "md5 fim PesNoChaoNpc: $(md5sum "$S/Avatar/PesNoChaoNpc.cs" | cut -c1-8)"
log "SOLA terminada"
