#!/bin/bash
# P09 — UM Play (método de 25/11 15:55). Espera a trava (20 s), pega; com o editor FORA do Play:
#  - desfaz a C (gato da diária −18 mm no Play de 19:07 > ±8: critério "fica só se ±8") → mede o gato da diária SEM ela (linha de base);
#  - aplica a D2 (só o Cachorro_Mandado: visual preso ao chão sob a raiz, sem queda livre).
# Play: Vila (regressão + gato da diária/cão que persegue), Cachorro_Mandado solto/escada/descendo, capivara na margem do lago às 12 h,
# fotos de câmera livre sem jogador, sem HUD e sem o marcador da missão. Juiz da D2: fica se o pior quadro E a pior passada do
# Cachorro_Mandado melhorarem em relação ao Play de 19:07 (p5_*) e o censo da Vila dele ficar em ±8 mm; senão desfaz (fora do Play).
# Sai, fecha o editor, QualitySettings DEPOIS de fechar, rmdir da trava, commit por caminho.
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play6"; mkdir -p "$E"; LOG="$W/medidas/play6.log"
# 25/11 (coordenador): LEI do Eduardo = PATA×CHÃO na malha, régua −1…+8 mm (no máximo 1 mm de penetração), não ±8
dentro() { [ -n "$1" ] && awk -v a="$1" 'BEGIN{split(a,p," "); exit !(p[1] <= 0.008 && p[2] >= -0.001)}'; }
M="$W/medidas"; num() { sed -n 2p "$M/$1.txt" 2>/dev/null | grep -o "$2 -\?[0-9,]*" | head -1 | grep -o "\-\?[0-9,]*$" | tr ',' '.'; }
regua_rastro() { local f="$W/medidas/$1.txt"; [ -s "$f" ] || return 2; local p m; p=$(num "$1" "o pior:"); m=$(num "$1" "mín"); awk "BEGIN{exit !(${p:-1} <= 0.008 && ${m:--1} >= -0.001)}"; }
soltar() { rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas"; }
unity_aberto() { tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi "unity.exe"; }
while :; do
  [ -e "$T/.PARAR_MEMORIA" ] && { sleep 20; continue; }
  if mkdir "$T/.trava_unity" 2>/dev/null; then echo "P09 — UM Play (D2, C) — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"
    mkdir "$T/.trava_codigo" 2>/dev/null; echo "P09 — $(date '+%d/%m %H:%M')" > "$T/.trava_codigo/dono.txt"; break; fi
  sleep 20
done
log "trava pega"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
# gravar no Assets só com o editor fechado ou fora do Play
if unity_aberto; then rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor em Play"; soltar; exit 1; }; fi
desfaz_C; (cd "$W"; python -I aplicar_mandado2.py) | tee -a "$LOG" | grep -q "gravado" && { marca D2; log "D2 aplicada"; } || log "D2 NÃO aplicada"
for k in E G; do (cd "$W"; python -I aplicar_patas.py $k) | tee -a "$LOG" | grep -q "gravado" && { marca $k; log "$k aplicada"; } || log "$k NÃO aplicada"; done
if unity_aberto && rs so_play.cs 20 | grep -q "play=False compilando=False"; then log "editor aberto: compila nele"; else reiniciar || { fechar_editor; qs; soltar; exit 1; }; fi
compilar || { log "erro de compilação: devolvo C, D2, E, G"; aplica_C; (cd "$W"; python -I aplicar_mandado2.py --desfazer; python -I aplicar_patas.py --desfazer E; python -I aplicar_patas.py --desfazer G); compilar; fechar_editor; qs; soltar; exit 1; }
reiniciar || { fechar_editor; qs; soltar; exit 1; }
if entrar; then
  if pronto 36 4 5 "Vila"; then
    censo p6_vila 15 30 90 sem_esperar; rastro p6_mandado_livre cachorro_missao 0 30; sleep 2; censo_ok p6_vila
    arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro p6_mandado_escada cachorro_missao 0 14
    arg p09_censo "mandado 5.5 0.3 49.5 5" 40 | tee -a "$LOG"; rastro p6_mandado_desce cachorro_missao 0 6
    gato_cao p6
    arg p09_censo "hora 12" 30 >/dev/null; foto2 p6_mandado cachorro_missao 0; foto2 p6_gato gato 0
  fi
  if pronto -195 0.5 -248 "margem do lago"; then
    censo p6_lago 12 20 25; foto2 p6_capivara mata_Capivara 0
  fi
fi
sair
# juiz da D2
num_def() { sed -n 2p "$M/$1.txt" 2>/dev/null | grep -o "$2 -\?[0-9,]*" | head -1 | grep -o "\-\?[0-9,]*$" | tr ',' '.'; }
JD2=sim
for f in livre desce; do
  a=$(num p5_mandado_$f "máx"); d=$(num p6_mandado_$f "máx"); pa=$(num p5_mandado_$f "o pior:"); pd=$(num p6_mandado_$f "o pior:")
  log "  Cachorro_Mandado $f: máx $a → $d m; pior passada $pa → $pd m"
  [ -z "$d" ] && { JD2="SEM MEDIDA"; continue; }
  regua_rastro p6_mandado_$f || JD2="nao ($f fora de −1…+8 mm: $(sed -n 2p "$M/p6_mandado_$f.txt" | cut -c1-110))"
done
mv=$(pior "$M/p6_vila.txt" "cachorro_missao"); dentro "$mv" || JD2="nao (censo da Vila $mv fora de −1…+8 mm)"
log "JUIZ D2: $JD2"
# juiz da E (Cachorro_Mandado parado na escada): ±8 mm na pior passada e no mínimo, ou melhor que o p5, e 0 junta fora
nj=0; for f in "$M"/p6_*.txt; do x=$(grep -o "JUNTAS fora da faixa: [0-9]*" "$f" | grep -o "[0-9]*$"); y=$(grep -o "quadros com junta fora (ApoioNoChao): [0-9]*" "$f" | grep -o "[0-9]*$"); nj=$(( nj + ${x:-0} + ${y:-0} )); done
log "JUNTAS fora da faixa (todos os censos p6): $nj"
a=$(num p5_mandado_escada "máx"); d=$(num p6_mandado_escada "máx"); mi_a=$(num p5_mandado_escada "mín"); mi_d=$(num p6_mandado_escada "mín"); pd=$(num p6_mandado_escada "o pior:")
log "  Cachorro_Mandado escada: máx $a → $d, mín $mi_a → $mi_d, pior passada → $pd m"
JE=sim; [ -z "$d" ] && JE="SEM MEDIDA" || regua_rastro p6_mandado_escada || JE="nao (escada fora de −1…+8 mm: mín $mi_d, pior passada $pd)"; [ "$nj" -gt 0 ] && JE="nao ($nj juntas fora)"
log "JUIZ E: $JE"
# juiz da G (galinhas): ±8 mm, ou ao menos não pior que o p5, e 0 junta fora
ga=$(pior "$M/p5_vila.txt" "$M/p5_gato_foge.txt" "$M/p5_gato_segue.txt" "$M/p5_cao_atras.txt" "galinha"); gd=$(pior "$M/p6_vila.txt" "$M/p6_gato_foge.txt" "$M/p6_gato_segue.txt" "$M/p6_cao_atras.txt" "galinha")
JG=sim; [ -z "$gd" ] && JG="SEM MEDIDA" || { dentro "$gd" || JG="nao (antes $ga, agora $gd; régua −1…+8 mm)"; }; [ "$nj" -gt 0 ] && JG="nao ($nj juntas fora)"
log "JUIZ G: $JG (antes $ga, agora $gd)"
if { [ "$JD2" != "sim" ] && feito D2; } || { [ "$JE" != "sim" ] && feito E; } || { [ "$JG" != "sim" ] && feito G; }; then reiniciar && fora_do_play && {
  [ "$JD2" != "sim" ] && feito D2 && { (cd "$W"; python -I aplicar_mandado2.py --desfazer) | tee -a "$LOG"; rm -f "$E/D2.ok"; }
  [ "$JE" != "sim" ] && feito E && { (cd "$W"; python -I aplicar_patas.py --desfazer E) | tee -a "$LOG"; rm -f "$E/E.ok"; }
  [ "$JG" != "sim" ] && feito G && { (cd "$W"; python -I aplicar_patas.py --desfazer G) | tee -a "$LOG"; rm -f "$E/G.ok"; }
  compilar; }; fi
fechar_editor; qs; soltar
log "QualitySettings depois de fechar: $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; $(( ($(date +%s) - T0) / 60 )) min"
for t in cao_rua gato galinha cachorro_missao gato_missao cao_atras mata_Capivara; do
  log "  $t: antes(p5) $(pior "$M/p5_vila.txt" "$M/p5_gato_foge.txt" "$M/p5_gato_segue.txt" "$M/p5_cao_atras.txt" "$t") | agora(p6) $(pior "$M/p6_vila.txt" "$M/p6_gato_foge.txt" "$M/p6_gato_segue.txt" "$M/p6_cao_atras.txt" "$M/p6_lago.txt" "$t") $(dentro "$(pior "$M/p6_vila.txt" "$M/p6_gato_foge.txt" "$M/p6_gato_segue.txt" "$M/p6_cao_atras.txt" "$M/p6_lago.txt" "$t")" && echo "[dentro de −1…+8]" || echo "[FORA de −1…+8]")"; done
( cd "$REPO"; P="tools/pedidos_2026-11-23/p09_animais_flutuando"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
  F=("$P/medidas" "$P/estado_play6" "$P/play6.sh" "$P/aplicar_mandado2.py" "$P/aplicar_patas.py" "$P/novo/Scripts/Mundo/PatasNoDegrau.cs" "$P/antes" "$S/Mundo/ApoioNoChao.cs" "$S/Mundo/PatasNoDegrau.cs" "$S/Mundo/PatasNoDegrau.cs.meta" "$S/Demo/Cachorro.cs" "$S/Animais/GalinhasMundo.cs" "$S/Diarias/GatoMissao.cs" "$S/Perseguicao/CaoAtras.cs" "tools/ue/rs/p09_censo.cs" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  for j in "$P/bichos_extra_aplicado.json" "$P/mandado2_aplicado.json" "$P/patas_aplicado.json"; do [ -e "$j" ] || git ls-files --error-unmatch "$j" >/dev/null 2>&1 && F+=("$j"); done
  G2=(); for x in "${F[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done; F=("${G2[@]}"); git add -A -- "${F[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): um Play — C desfeita (gato da diária −18 mm), D2 ($JD2), E ($JE), G ($JG), capivara na margem às 12 h, fotos sem marcador

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${F[@]}" && log "commit: $(git log -1 --format='%h %s' -- "$P/play6.sh" | cut -c1-80)" )
