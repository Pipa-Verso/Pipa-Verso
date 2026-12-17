#!/bin/bash
# t03: espera ser a 1ª linha da fila e a trava estar livre; pega, apaga a linha da fila
cd "D:/Pipa Verse/Pipa-Verse/tools"
Q=agentes_12-11/fila_trava.txt
for i in $(seq 1 20000); do
  if [ "$(head -1 $Q | tr -d '\r ')" = "t03" ] && mkdir .trava_unity 2>/dev/null; then
    echo "t03 re_bike $(date) (aplicar Pedalar/AjustesBike + teste Play arrancada/re/freio <=10 min)" > .trava_unity/dono.txt
    sed -i '1d' $Q; echo "PEGUEI $(date)"; exit 0
  fi
  grep -qx "t03" <(tr -d '\r ' < $Q) || { echo "SAI DA FILA? $(date)"; exit 1; }
  sleep 3
done
