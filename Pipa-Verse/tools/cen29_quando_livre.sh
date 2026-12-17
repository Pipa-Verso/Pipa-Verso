#!/bin/bash
# espera a trava ficar livre e roda: bash cen29_quando_livre.sh <passos> <log>
cd "D:/Pipa Verse/Pipa-Verse/tools"
for i in $(seq 1 3000); do
  if [ ! -d .trava_unity ]; then out=$(bash cen29_sessao.sh "$1" 2>&1); echo "$out" > "$2"; echo "$out" | grep -q "TRAVA OCUPADA\|NAO ENTRO" || { echo "$out"; exit 0; }; fi
  python -c "import time;time.sleep(1.5)"
done; echo "desisti $(date +%H:%M)"
