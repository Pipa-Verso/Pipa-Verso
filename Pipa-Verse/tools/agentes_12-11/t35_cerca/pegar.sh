#!/bin/bash
# fila justa (regra 14:00): só pega a trava quando t35 é a 1ª linha da fila
cd "D:/Pipa Verse/Pipa-Verse/tools"; F=agentes_12-11/fila_trava.txt
while true; do
  if [ "$(head -1 $F | tr -d '\r ')" = "t35" ] && mkdir .trava_unity 2>/dev/null; then
    echo "t35 cerca $(date '+%H:%M:%S')" > .trava_unity/dono.txt; sed -i '1d' $F
    r=$(timeout 100 bash rs.sh so_play.cs 80 2>&1 | grep -o 'play=[^"]*'); echo "PEGUEI $r"; exit 0; fi
  sleep 1
done
