#!/bin/bash
# P09 — ordem do coordenador (25/11 20:2x): espera SÓ a tools/.trava_unity ficar livre (a cada 20 s), pega à mão com o dono do P09,
# roda o play8.sh UMA vez e termina. Não aplica nada sem a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"
while :; do
  if [ ! -e "$T/.PARAR_MEMORIA" ] && mkdir "$T/.trava_unity" 2>/dev/null; then
    echo "P09 — Play 8 — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"
    if mkdir "$T/.trava_codigo" 2>/dev/null; then echo "P09 — Play 8 — $(date '+%d/%m %H:%M')" > "$T/.trava_codigo/dono.txt"; break; fi
    rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"   # a de código está com outro: devolve e tenta de novo
  fi
  sleep 20
done
bash "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/play8.sh"
