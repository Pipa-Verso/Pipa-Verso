#!/bin/bash
# P09 — Play 9 (coordenador 25/11 21:1x): o Cachorro_Mandado NÃO PARA em degrau (aplicar_s.py; sem pose nova, sem IK).
# Chamado com as travas JÁ pegas pelo P09 (cadeia.sh). Fora do Play aplica a S; Play: Vila, cão mandado para a Escada_1461 e
# 30 s de rastro quadro a quadro. Juiz: nenhum quadro PARADO (vel < 0,15) com o contato sobre colisor Escada* nos últimos 2/3 do
# rastro (o 1º terço é a chegada) e, onde ele pausa, pata de apoio −1…+8 mm. Reprovou → desfaz a S (fora do Play).
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play9"; mkdir -p "$E"; LOG="$W/medidas/play9.log"; M="$W/medidas"
soltar() { rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas"; }
unity_aberto() { tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi "unity.exe"; }
grep -q "^P09" "$T/.trava_unity/dono.txt" 2>/dev/null && grep -q "^P09" "$T/.trava_codigo/dono.txt" 2>/dev/null || { echo "travas não estão com o P09 — nada feito"; exit 1; }
log "trava pega (Play 9)"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
if unity_aberto; then rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor em Play"; soltar; exit 1; }; fi
(cd "$W"; python -I aplicar_s.py) | tee -a "$LOG" | grep -q "gravado\|já aplicado" && { marca S; log "S aplicada"; } || log "S NÃO aplicada"
if unity_aberto && rs so_play.cs 20 | grep -q "play=False compilando=False"; then log "editor aberto: compila nele"; else reiniciar || { fechar_editor; qs; soltar; exit 1; }; fi
compilar || { (cd "$W"; python -I aplicar_s.py --desfazer); compilar; fechar_editor; qs; soltar; exit 1; }
reiniciar || { fechar_editor; qs; soltar; exit 1; }
if entrar && pronto 36 4 5 "Vila"; then
  arg p09_censo "hora 12" 30 >/dev/null
  arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro p9_mandado_escada cachorro_missao 0 30
  foto2 p9_mandado cachorro_missao 0
fi
sair
f="$M/p9_mandado_escada.txt"; JS="SEM MEDIDA"
if [ -s "$f" ] && ! head -1 "$f" | grep -q "Cachorro_Mandado"; then JS="SEM MEDIDA (o rastro não é do Cachorro_Mandado: $(head -1 "$f"))"
elif [ -s "$f" ]; then
  n=$(grep -c "^  " "$f"); ini=$(( n / 3 ))
  parado_degrau=$(grep "^  " "$f" | tail -n +$((ini+1)) | awk -F'|' '{ if ($3 ~ /vel 0,[01]/ && $0 ~ /chão [-0-9,]* Escada/) c++ } END{print c+0}')
  regua=$(grep "^  " "$f" | tail -n +$((ini+1)) | awk -F'|' '$3 ~ /vel 0,[01]/ {split($1,a," "); v=a[3]; gsub(",",".",v); v+=0; if(v< -0.001||v>0.008) c++} END{print c+0}')
  log "Cachorro_Mandado na Escada_1461 (últimos 2/3 do rastro): quadros parados com pata em degrau = $parado_degrau; quadros parados fora de −1…+8 mm = $regua"
  [ "$parado_degrau" = 0 ] && [ "$regua" = 0 ] && JS=sim || JS="nao (parado em degrau $parado_degrau, fora da régua $regua)"
fi
log "JUIZ S: $JS"
if [ "$JS" != sim ] && feito S; then reiniciar && fora_do_play && { (cd "$W"; python -I aplicar_s.py --desfazer) | tee -a "$LOG"; rm -f "$E/S.ok"; compilar; }; fi
fechar_editor; qs; soltar
log "QualitySettings depois de fechar: $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; $(( ($(date +%s) - T0) / 60 )) min"
( cd "$REPO"; P="tools/pedidos_2026-11-23/p09_animais_flutuando"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
  L=("$P/medidas" "$P/estado_play9" "$P/play9.sh" "$P/aplicar_s.py" "$P/antes" "$P/s_aplicado.json" "$S/Demo/Cachorro.cs" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): Play 9 — Cachorro_Mandado não para em degrau (S: $JS)

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )
