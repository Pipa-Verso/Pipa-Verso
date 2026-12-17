#!/bin/bash
# P09 — UM Play (método de 25/11 15:55), régua do Eduardo pata×chão −1…+8 mm (coordenador 19:2x).
# Fora do Play (trava pega, editor fechado ou fora do Play): C de volta + F (aplicar_f.py: N = ApoioNoChao com SolaNoOsso e D2;
# M = Cachorro_Mandado, G = galinhas, C2 = gato da diária ligam SolaNoOsso). Play: Vila (regressão, Cachorro_Mandado solto/escada/
# descendo, gato da diária, cão que persegue), capivara MEDIDA perto dela (o jogador vai até a capivara: o censo é centrado no
# jogador, raio 25 m — no Play de 19:29 ela estava longe e não entrou), fotos de câmera livre sem jogador/HUD/marcador/farol.
# Juízes na régua; cada chave que reprovar é desfeita (fora do Play). Fecha, QualitySettings DEPOIS de fechar, solta, commit.
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play7"; mkdir -p "$E"; LOG="$W/medidas/play7.log"; M="$W/medidas"
dentro() { [ -n "$1" ] && awk -v a="$1" 'BEGIN{split(a,p," "); exit !(p[1] <= 0.008 && p[2] >= -0.001)}'; }
num() { sed -n 2p "$M/$1.txt" 2>/dev/null | grep -o "$2 -\?[0-9,]*" | head -1 | grep -o "\-\?[0-9,]*$" | tr ',' '.'; }
regua_rastro() { [ -s "$M/$1.txt" ] || return 2; local p m; p=$(num "$1" "o pior:"); m=$(num "$1" "mín"); awk "BEGIN{exit !(${p:-1} <= 0.008 && ${m:--1} >= -0.001)}"; }
soltar() { rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas"; }
unity_aberto() { tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi "unity.exe"; }
F() { (cd "$W"; python -I aplicar_f.py "$@") | tee -a "$LOG"; }
while :; do
  [ -e "$T/.PARAR_MEMORIA" ] && { sleep 20; continue; }
  if mkdir "$T/.trava_unity" 2>/dev/null; then echo "P09 — UM Play (F, C) — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"
    mkdir "$T/.trava_codigo" 2>/dev/null; echo "P09 — $(date '+%d/%m %H:%M')" > "$T/.trava_codigo/dono.txt"; break; fi
  sleep 20
done
log "trava pega"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
if unity_aberto; then rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor em Play"; soltar; exit 1; }; fi
aplica_C && marca C
for k in N M G C2; do F $k | grep -q "gravado" && { marca $k; log "F/$k aplicada"; } || log "F/$k NÃO aplicada"; done
git -C "$REPO" checkout -- tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Diarias tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Perseguicao 2>/dev/null
if unity_aberto && rs so_play.cs 20 | grep -q "play=False compilando=False"; then log "editor aberto: compila nele"; else reiniciar || { fechar_editor; qs; soltar; exit 1; }; fi
compilar || { log "erro de compilação: desfaço F e C"; for k in C2 G M N; do F --desfazer $k; done; desfaz_C; compilar; fechar_editor; qs; soltar; exit 1; }
reiniciar || { fechar_editor; qs; soltar; exit 1; }
if entrar; then
  if pronto 36 4 5 "Vila"; then
    censo p7_vila 15 30 90 sem_esperar; rastro p7_mandado_livre cachorro_missao 0 30; sleep 2; censo_ok p7_vila
    arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro p7_mandado_escada cachorro_missao 0 14
    arg p09_censo "mandado 5.5 0.3 49.5 5" 40 | tee -a "$LOG"; rastro p7_mandado_desce cachorro_missao 0 6
    gato_cao p7
    arg p09_censo "hora 12" 30 >/dev/null; foto2 p7_mandado cachorro_missao 0; foto2 p7_gato gato 0; foto2 p7_galinha galinha 0
  fi
  # capivara: onde ela está (lista), jogador a 3 m dela, censo de 25 m centrado no jogador
  cp=$(arg p09_censo "lista mata_Capivara" 30 | grep -o "Capivara[^ ]* -\?[0-9.,]* -\?[0-9.,]* -\?[0-9.,]*" | head -1); log "capivara: $cp"
  set -- $cp
  if [ $# -ge 4 ]; then x=$(echo "$2" | tr ',' '.'); y=$(echo "$3" | tr ',' '.'); z=$(echo "$4" | tr ',' '.')
    if pronto "$(awk -v a="$x" 'BEGIN{print a+3}')" "$y" "$z" "capivara"; then censo p7_capivara 12 20 25; foto2 p7_capivara mata_Capivara 0; fi
  else log "capivara não achada na lista — SEM MEDIDA"; fi
fi
sair
# ------------------------------------------------------------------ juízes (régua −1…+8 mm)
nj=0; for f in "$M"/p7_*.txt; do x=$(grep -o "JUNTAS fora da faixa: [0-9]*" "$f" | grep -o "[0-9]*$"); nj=$(( nj + ${x:-0} )); done
JM=sim; for f in livre desce; do regua_rastro p7_mandado_$f || JM="nao ($f: $(sed -n 2p "$M/p7_mandado_$f.txt" | cut -c1-110))"; done
mv=$(pior "$M/p7_vila.txt" "cachorro_missao"); [ -n "$mv" ] && ! dentro "$mv" && JM="nao (censo $mv)"
JG=sim; g=$(pior "$M/p7_vila.txt" "$M/p7_gato_foge.txt" "$M/p7_gato_segue.txt" "$M/p7_cao_atras.txt" "galinha"); dentro "$g" || JG="nao (galinha $g)"
JC=sim; c=$(pior "$M/p7_gato_foge.txt" "$M/p7_gato_segue.txt" "$M/p7_cao_atras.txt" "$M/p7_capivara.txt" "gato_missao|cao_atras"); dentro "$c" || JC="nao (gato da diária/cão que persegue $c)"
log "JUNTAS fora: $nj | JUIZ Cachorro_Mandado (D2+sola)=$JM | galinhas=$JG | gato da diária+C=$JC | escada (sem correção nova): $(sed -n 2p "$M/p7_mandado_escada.txt" 2>/dev/null | cut -c1-120)"
DES=""; [ "$JM" != sim ] && feito M && DES="$DES M"; [ "$JG" != sim ] && feito G && DES="$DES G"; [ "$JC" != sim ] && { feito C2 && DES="$DES C2"; feito C && DES="$DES C"; }
if [ -n "$DES" ]; then reiniciar && fora_do_play && {
  for k in $DES; do case $k in C) desfaz_C ;; *) F --desfazer $k ;; esac; rm -f "$E/$k.ok"; done
  feito M || feito G || feito C2 || { F --desfazer N; rm -f "$E/N.ok"; }
  compilar; }; fi
log "desfeitas:${DES:- nenhuma}"
fechar_editor; qs; soltar
log "QualitySettings depois de fechar: $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; $(( ($(date +%s) - T0) / 60 )) min"
for t in cao_rua gato galinha cachorro_missao gato_missao cao_atras mata_Capivara; do
  a=$(pior "$M/p6_vila.txt" "$M/p6_gato_foge.txt" "$M/p6_gato_segue.txt" "$M/p6_cao_atras.txt" "$M/p6_lago.txt" "$t"); d=$(pior "$M/p7_vila.txt" "$M/p7_gato_foge.txt" "$M/p7_gato_segue.txt" "$M/p7_cao_atras.txt" "$M/p7_capivara.txt" "$t")
  log "  $t: antes(p6) $a | agora(p7) $d $(dentro "$d" && echo '[dentro −1…+8]' || echo '[FORA −1…+8]')"; done
for f in livre escada desce; do log "  Cachorro_Mandado $f: p6 $(sed -n 2p "$M/p6_mandado_$f.txt" | cut -c1-80) | p7 $(sed -n 2p "$M/p7_mandado_$f.txt" 2>/dev/null | cut -c1-80)"; done
( cd "$REPO"; P="tools/pedidos_2026-11-23/p09_animais_flutuando"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
  L=("$P/medidas" "$P/estado_play7" "$P/play7.sh" "$P/aplicar_f.py" "$P/antes" "$P/f_aplicado.json" "$P/bichos_extra_aplicado.json" "$S/Mundo/ApoioNoChao.cs" "$S/Demo/Cachorro.cs" "$S/Animais/GalinhasMundo.cs" "$S/Diarias/GatoMissao.cs" "$S/Perseguicao/CaoAtras.cs" "tools/ue/rs/p09_censo.cs" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): um Play — sola no osso (F) + D2 no Cachorro_Mandado ($JM), galinhas ($JG), gato da diária com a C ($JC); capivara medida perto dela; régua −1…+8 mm

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )
