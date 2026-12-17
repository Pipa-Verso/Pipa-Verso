#!/bin/bash
# t34: espera ser o 1º da fila e a trava estar livre; pega a trava; roda o script $1; solta (se $2 != segura)
cd "/d/Pipa Verse/Pipa-Verse/tools"; F=agentes_12-11/fila_trava.txt
while true; do
  if [ "$(head -1 $F | tr -d '\r ')" = "t34" ] && mkdir .trava_unity 2>/dev/null; then
    echo "t34 solo $(date) ($3)" > .trava_unity/dono.txt; sed -i '1d' $F; break; fi
  sleep 15; done
until r=$(timeout 100 bash rs.sh so_play.cs 60 2>&1); [[ "$r" == *"play=False compilando=False"* ]]; do sleep 10; done
echo "TRAVA $(date)"
[ -n "$1" ] && timeout 600 bash rs.sh $1 580 2>&1 | grep -o '"result":"[^}]*\|Error.*' | head -c 4000
if [ "$2" != "segura" ]; then rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "SOLTEI $(date)"; fi
