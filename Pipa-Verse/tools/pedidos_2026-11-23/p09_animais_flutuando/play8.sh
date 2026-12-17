#!/bin/bash
# P09 — UM Play (método de 25/11 15:55), régua do Eduardo pata×chão −1…+8 mm (coordenador 19:2x).
# Fora do Play (trava pega, editor fechado ou fora do Play): C de volta + F (aplicar_h.py: N = ApoioNoChao com SolaNoOsso e D2;
# M = Cachorro_Mandado, G = galinhas, C2 = gato da diária ligam SolaNoOsso). Play: Vila (regressão, Cachorro_Mandado solto/escada/
# descendo, gato da diária, cão que persegue), capivara MEDIDA perto dela (o jogador vai até a capivara: o censo é centrado no
# jogador, raio 25 m — no Play de 19:29 ela estava longe e não entrou), fotos de câmera livre sem jogador/HUD/marcador/farol.
# Juízes na régua; cada chave que reprovar é desfeita (fora do Play). Fecha, QualitySettings DEPOIS de fechar, solta, commit.
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play8"; mkdir -p "$E"; LOG="$W/medidas/play8.log"; M="$W/medidas"
dentro() { [ -n "$1" ] && awk -v a="$1" 'BEGIN{split(a,p," "); exit !(p[1] <= 0.008 && p[2] >= -0.001)}'; }
num() { sed -n 2p "$M/$1.txt" 2>/dev/null | grep -o "$2 -\?[0-9,]*" | head -1 | grep -o "\-\?[0-9,]*$" | tr ',' '.'; }
regua_rastro() { [ -s "$M/$1.txt" ] || return 2; local p m; p=$(num "$1" "o pior:"); m=$(num "$1" "mín"); awk "BEGIN{exit !(${p:-1} <= 0.008 && ${m:--1} >= -0.001)}"; }
soltar() { rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas"; }
unity_aberto() { tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi "unity.exe"; }
F() { (cd "$W"; python -I aplicar_h.py "$@") | tee -a "$LOG"; }
# REGRAS do lote 5: este roteiro NÃO pega a trava nem espera em laço. Rode-o À MÃO só depois de: a linha P09 ser a 1ª de
# tools/.fila_unity.txt, a trava estar livre, e pegar a trava à mão (mkdir tools/.trava_unity + dono.txt "P09 — Play 8 — hora",
# e tools/.trava_codigo). Sem isso ele avisa e sai sem mexer em nada.
# 25/11 20:2x (coordenador): a fila não vale mais, só a trava.
grep -q "^P09" "$T/.trava_unity/dono.txt" 2>/dev/null || { echo "a trava não está com o P09 — nada feito"; exit 1; }
grep -q "^P09" "$T/.trava_codigo/dono.txt" 2>/dev/null || { echo "a trava de código não está com o P09 — nada feito"; exit 1; }
log "trava pega"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
if unity_aberto; then rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor em Play"; soltar; exit 1; }; fi
aplica_C && marca C
for k in N M G C2 R; do F $k | grep -q "gravado" && { marca $k; log "H/$k aplicada"; } || log "H/$k NÃO aplicada"; done
git -C "$REPO" checkout -- tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Diarias tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Perseguicao 2>/dev/null
if unity_aberto && rs so_play.cs 20 | grep -q "play=False compilando=False"; then log "editor aberto: compila nele"; else reiniciar || { fechar_editor; qs; soltar; exit 1; }; fi
compilar || { log "erro de compilação: desfaço F e C"; for k in R C2 G M N; do F --desfazer $k; done; desfaz_C; compilar; fechar_editor; qs; soltar; exit 1; }
reiniciar || { fechar_editor; qs; soltar; exit 1; }
if entrar; then
  if pronto 36 4 5 "Vila"; then
    censo p8_vila 15 30 90 sem_esperar; rastro p8_mandado_livre cachorro_missao 0 30; sleep 2; censo_ok p8_vila
    arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro p8_mandado_escada cachorro_missao 0 14
    arg p09_censo "mandado 5.5 0.3 49.5 5" 40 | tee -a "$LOG"; rastro p8_mandado_desce cachorro_missao 0 6
    arg p09_censo "hora 12" 30 >/dev/null; foto2 p8_mandado cachorro_missao 0; foto2 p8_gato gato -1; foto2 p8_galinha galinha -1   # -1 = o mais perto do jogador (setor carregado)
  fi
  # gato da diária pelo NOME, no ponto da missão (JogoDiarias.cs:366: casa da Dona Cida (JogoDiarias.cs:65) + (14, 0, −9)), de dia
  if pronto -31.8 0.5 50 "casa da Dona Cida"; then
    arg p09_censo "hora 12" 30 >/dev/null; arg p09_censo "teste_gato -31.8 0.5 47" 40 | tee -a "$LOG"; sleep 3; censo p8_gato_foge 12 20 25
    foto2 p8_gato_diaria gato_missao 0
    arg p09_censo "teste_gato pegar" 40 >/dev/null; arg p09_censo "jogador p8_jog_gato 1 0 andar 10" 40 >/dev/null; censo p8_gato_segue 12 12 25
    arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2; arg p09_censo "jogador p8_jog_cao -1 0 correr 12" 40 >/dev/null; censo p8_cao_atras 12 14 30
  fi
  # capivara: onde ela está (lista), jogador a 3 m dela, censo de 25 m centrado no jogador
  cp=$(arg p09_censo "lista mata_Capivara" 30 | grep -o "Capivara[^ ]* -\?[0-9.,]* -\?[0-9.,]* -\?[0-9.,]*" | head -1); log "capivara: $cp"
  set -- $cp
  if [ $# -ge 4 ]; then x=$(echo "$2" | tr ',' '.'); y=$(echo "$3" | tr ',' '.'); z=$(echo "$4" | tr ',' '.')
    if pronto "$(awk -v a="$x" 'BEGIN{print a+3}')" "$y" "$z" "capivara"; then
      r=$(arg p09_censo "pedra_seca 0" 60); log "pedra: $r"   # capivara EM CIMA de uma Pedras_lago, 4 cantos conferidos por raio
      sleep 3; censo p8_capivara 12 20 25; foto2 p8_capivara mata_Capivara 0; fi
  else log "capivara não achada na lista — SEM MEDIDA"; fi
fi
sair
# ------------------------------------------------------------------ juízes (régua −1…+8 mm)
nj=0; for f in "$M"/p8_*.txt; do x=$(grep -o "JUNTAS fora da faixa: [0-9]*" "$f" | grep -o "[0-9]*$"); nj=$(( nj + ${x:-0} )); done
JM=sim; for f in livre desce; do regua_rastro p8_mandado_$f || JM="nao ($f: $(sed -n 2p "$M/p8_mandado_$f.txt" | cut -c1-110))"; done
mv=$(pior "$M/p8_vila.txt" "cachorro_missao"); [ -n "$mv" ] && ! dentro "$mv" && JM="nao (censo $mv)"
JG=sim; g=$(pior "$M/p8_vila.txt" "$M/p8_gato_foge.txt" "$M/p8_gato_segue.txt" "$M/p8_cao_atras.txt" "galinha"); dentro "$g" || JG="nao (galinha $g)"
JC=sim; c=$(pior "$M/p8_gato_foge.txt" "$M/p8_gato_segue.txt" "$M/p8_cao_atras.txt" "$M/p8_capivara.txt" "gato_missao|cao_atras"); dentro "$c" || JC="nao (gato da diária/cão que persegue $c)"
JR=sim; rr=$(pior "$M/p8_vila.txt" "$M/p8_gato_foge.txt" "$M/p8_gato_segue.txt" "$M/p8_cao_atras.txt" "cao_rua"); dentro "$rr" || JR="nao (cão de rua $rr)"
log "JUNTAS fora: $nj | JUIZ cão de rua (H/R)=$JR | Cachorro_Mandado (D2+sola)=$JM | galinhas=$JG | gato da diária+C=$JC | escada (sem correção nova): $(sed -n 2p "$M/p8_mandado_escada.txt" 2>/dev/null | cut -c1-120)"
DES=""; [ "$JR" != sim ] && feito R && DES="$DES R"; [ "$JM" != sim ] && feito M && DES="$DES M"; [ "$JG" != sim ] && feito G && DES="$DES G"; [ "$JC" != sim ] && { feito C2 && DES="$DES C2"; feito C && DES="$DES C"; }
if [ -n "$DES" ]; then reiniciar && fora_do_play && {
  for k in $DES; do case $k in C) desfaz_C ;; *) F --desfazer $k ;; esac; rm -f "$E/$k.ok"; done
  feito M || feito G || feito C2 || feito R || { F --desfazer N; rm -f "$E/N.ok"; }
  compilar; }; fi
log "desfeitas:${DES:- nenhuma}"
fechar_editor; qs; soltar
log "QualitySettings depois de fechar: $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; $(( ($(date +%s) - T0) / 60 )) min"
for t in cao_rua gato galinha cachorro_missao gato_missao cao_atras mata_Capivara; do
  a=$(pior "$M/p7_vila.txt" "$M/p7_gato_foge.txt" "$M/p7_gato_segue.txt" "$M/p7_cao_atras.txt" "$M/p7_lago.txt" "$t"); d=$(pior "$M/p8_vila.txt" "$M/p8_gato_foge.txt" "$M/p8_gato_segue.txt" "$M/p8_cao_atras.txt" "$M/p8_capivara.txt" "$t")
  log "  $t: antes(p7) $a | agora(p8) $d $(dentro "$d" && echo '[dentro −1…+8]' || echo '[FORA −1…+8]')"; done
for f in livre escada desce; do log "  Cachorro_Mandado $f: p7 $(sed -n 2p "$M/p7_mandado_$f.txt" | cut -c1-80) | p8 $(sed -n 2p "$M/p8_mandado_$f.txt" 2>/dev/null | cut -c1-80)"; done
( cd "$REPO"; P="tools/pedidos_2026-11-23/p09_animais_flutuando"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
  L=("$P/medidas" "$P/estado_play8" "$P/play8.sh" "$P/aplicar_h.py" "$P/antes" "$P/h_aplicado.json" "$P/bichos_extra_aplicado.json" "$S/Mundo/ApoioNoChao.cs" "$S/Demo/Cachorro.cs" "$S/Animais/GalinhasMundo.cs" "$S/Animais/AnimaisCidade.cs" "$S/Diarias/GatoMissao.cs" "$S/Perseguicao/CaoAtras.cs" "tools/ue/rs/p09_censo.cs" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): um Play — sola na malha por quadro (H) + D2 no Cachorro_Mandado ($JM), cão de rua ($JR), galinhas ($JG), gato da diária com a C ($JC); capivara medida perto dela; régua −1…+8 mm

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )
