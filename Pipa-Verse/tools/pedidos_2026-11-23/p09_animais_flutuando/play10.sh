#!/bin/bash
# P09 — Play 10 (coordenador 25/11 23:20): UM Play pela trava (espera só a trava, a cada 20 s; pega à mão; solta na hora).
# Fora do Play: C + S2 (cachorro não para em degrau, caminho completo) + G2 (galinha fora de borda de desnível) + K (ajuste das patas só
# sobe acima de VelSemBaixar: Demo.Cachorro 1,0 m/s, gato da diária 0,3 m/s). Play na Vila: censo dos bichos, Cachorro_Mandado solto e
# mandado à Escada_1461 (rastro 30 s), gato da diária pelo NOME no ponto da missão, cão que persegue, fotos pelo nome. Régua −1…+8 mm.
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play10"; mkdir -p "$E"; LOG="$W/medidas/play10.log"; M="$W/medidas"
dentro() { [ -n "$1" ] && awk -v a="$1" 'BEGIN{split(a,p," "); exit !(p[1] <= 0.008 && p[2] >= -0.001)}'; }
num() { sed -n 2p "$M/$1.txt" 2>/dev/null | grep -o "$2 -\?[0-9,]*" | head -1 | grep -o "\-\?[0-9,]*$" | tr ',' '.'; }
regua_rastro() { [ -s "$M/$1.txt" ] || return 2; local p m; p=$(num "$1" "o pior:"); m=$(num "$1" "mín"); awk "BEGIN{exit !(${p:-1} <= 0.008 && ${m:--1} >= -0.001)}"; }
soltar() { rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas"; }
unity_aberto() { tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi "unity.exe"; }
P() { (cd "$W"; python -I "$@") | tee -a "$LOG"; }
while :; do
  if [ ! -e "$T/.PARAR_MEMORIA" ] && mkdir "$T/.trava_unity" 2>/dev/null; then
    echo "P09 — Play 10 — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"
    if mkdir "$T/.trava_codigo" 2>/dev/null; then echo "P09 — Play 10 — $(date '+%d/%m %H:%M')" > "$T/.trava_codigo/dono.txt"; break; fi
    rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"
  fi
  sleep 20
done
log "trava pega (Play 10)"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
if unity_aberto; then rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor em Play"; soltar; exit 1; }; fi
aplica_C && marca C
git -C "$REPO" checkout -- tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Diarias tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Perseguicao 2>/dev/null
P aplicar_s.py | grep -q "gravado" && marca S
P aplicar_g2.py | grep -q "gravado" && marca G2
for k in A D C3; do P aplicar_k.py $k | grep -q "gravado" && marca K$k; done
log "aplicadas: $(ls "$E" | tr '\n' ' ')"
if unity_aberto && rs so_play.cs 20 | grep -q "play=False compilando=False"; then log "editor aberto: compila nele"; else reiniciar || { fechar_editor; qs; soltar; exit 1; }; fi
compilar || { log "erro: desfaço tudo"; for k in C3 D A; do P aplicar_k.py --desfazer $k; done; P aplicar_g2.py --desfazer; P aplicar_s.py --desfazer; desfaz_C; compilar; fechar_editor; qs; soltar; exit 1; }
reiniciar || { fechar_editor; qs; soltar; exit 1; }
if entrar && pronto 36 4 5 "Vila"; then
  censo q10_vila 15 30 90 sem_esperar; rastro q10_mandado_livre cachorro_missao 0 30; sleep 2; censo_ok q10_vila
  arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro q10_mandado_escada cachorro_missao 0 30
  arg p09_censo "hora 12" 30 >/dev/null; foto2 q10_mandado cachorro_missao 0; foto2 q10_galinha galinha -1
  if pronto -31.8 0.5 50 "casa da Dona Cida"; then
    arg p09_censo "hora 12" 30 >/dev/null; arg p09_censo "teste_gato -31.8 0.5 47" 40 | tee -a "$LOG"; sleep 3; censo q10_gato_foge 12 20 25
    foto2 q10_gato_diaria gato_missao 0
    arg p09_censo "teste_gato pegar" 40 >/dev/null; arg p09_censo "jogador q10_jog_gato 1 0 andar 10" 40 >/dev/null; censo q10_gato_segue 12 12 25
    arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2; arg p09_censo "jogador q10_jog_cao -1 0 correr 12" 40 >/dev/null; censo q10_cao_atras 12 14 30
  fi
fi
sair
# ------------------------------------------------------------------ juízes
JS="SEM MEDIDA"; f="$M/q10_mandado_escada.txt"
if [ -s "$f" ] && head -1 "$f" | grep -q "Cachorro_Mandado"; then
  n=$(grep -c "^  " "$f"); ini=$(( n / 3 ))
  pd=$(grep "^  " "$f" | tail -n +$((ini+1)) | awk -F'|' '{ if ($3 ~ /vel 0,[01]/ && $0 ~ /chão [-0-9,]* Escada/) c++ } END{print c+0}')
  rg=$(grep "^  " "$f" | tail -n +$((ini+1)) | awk -F'|' '$3 ~ /vel 0,[01]/ {split($1,a," "); v=a[3]; gsub(",",".",v); v+=0; if(v< -0.001||v>0.008) c++} END{print c+0}')
  [ "$pd" = 0 ] && [ "$rg" = 0 ] && JS=sim || JS="nao (parado em degrau $pd, parado fora da régua $rg)"
fi
JK="sim"; regua_rastro q10_mandado_livre || JK="nao (solto: $(sed -n 2p "$M/q10_mandado_livre.txt" 2>/dev/null | cut -c1-100))"
mv=$(pior "$M/q10_vila.txt" "cachorro_missao"); [ -n "$mv" ] && ! dentro "$mv" && JK="nao (censo $mv)"
g=$(pior "$M/q10_vila.txt" "$M/q10_gato_foge.txt" "$M/q10_gato_segue.txt" "$M/q10_cao_atras.txt" "galinha"); JG=sim; dentro "$g" || JG="nao (galinha $g)"
c=$(pior "$M/q10_gato_foge.txt" "$M/q10_gato_segue.txt" "$M/q10_cao_atras.txt" "gato_missao|cao_atras"); JC=sim; dentro "$c" || JC="nao (gato da diária/cão que persegue $c)"
log "JUIZ: S2 escada=$JS | K cachorro correndo=$JK | G2 galinhas=$JG | C+K gato da diária=$JC"
DES=""; [ "$JS" != sim ] && feito S && DES="$DES S"; [ "$JG" != sim ] && feito G2 && DES="$DES G2"; [ "$JK" != sim ] && feito KD && DES="$DES KD"; [ "$JC" != sim ] && { feito KC3 && DES="$DES KC3"; feito C && DES="$DES C"; }
if [ -n "$DES" ]; then reiniciar && fora_do_play && {
  for k in $DES; do case $k in S) P aplicar_s.py --desfazer ;; G2) P aplicar_g2.py --desfazer ;; KD) P aplicar_k.py --desfazer D ;; KC3) P aplicar_k.py --desfazer C3 ;; C) desfaz_C ;; esac; rm -f "$E/$k.ok"; done
  feito KD || feito KC3 || { P aplicar_k.py --desfazer A; rm -f "$E/KA.ok"; }
  compilar; }; fi
log "desfeitas:${DES:- nenhuma}"
fechar_editor; qs; soltar
log "QualitySettings depois de fechar: $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; $(( ($(date +%s) - T0) / 60 )) min"
for t in cao_rua gato galinha cachorro_missao gato_missao cao_atras; do
  a=$(pior "$M/p8_vila.txt" "$M/p8_gato_foge.txt" "$M/p8_gato_segue.txt" "$M/p8_cao_atras.txt" "$t"); d=$(pior "$M/q10_vila.txt" "$M/q10_gato_foge.txt" "$M/q10_gato_segue.txt" "$M/q10_cao_atras.txt" "$t")
  log "  $t: antes(p8) $a | agora(q10) $d $(dentro "$d" && echo '[dentro −1…+8]' || echo '[FORA −1…+8]')"; done
for f in livre escada; do log "  Cachorro_Mandado $f: $(sed -n 2p "$M/q10_mandado_$f.txt" 2>/dev/null | cut -c1-120)"; done
( cd "$REPO"; Pp="tools/pedidos_2026-11-23/p09_animais_flutuando"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
  L=("$Pp/medidas" "$Pp/estado_play10" "$Pp/play10.sh" "$Pp/aplicar_s.py" "$Pp/aplicar_g2.py" "$Pp/aplicar_k.py" "$Pp/antes" "$Pp/s_aplicado.json" "$Pp/g2_aplicado.json" "$Pp/k_aplicado.json" "$Pp/bichos_extra_aplicado.json" "$S/Mundo/ApoioNoChao.cs" "$S/Demo/Cachorro.cs" "$S/Animais/GalinhasMundo.cs" "$S/Diarias/GatoMissao.cs" "$S/Perseguicao/CaoAtras.cs" "tools/ue/rs/p09_censo.cs" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): Play 10 — S2 escada ($JS), K cachorro correndo ($JK), G2 galinhas ($JG), C+K gato da diária ($JC)

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )
