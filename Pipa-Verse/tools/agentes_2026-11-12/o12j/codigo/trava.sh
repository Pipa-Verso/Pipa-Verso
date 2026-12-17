#!/bin/bash
# uso: trava.sh pegar "descrição" [segundos_max] | trava.sh soltar
T="D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"
if [ "$1" = soltar ]; then
  if grep -q "o12j" "$T/dono.txt" 2>/dev/null; then rm -f "$T/dono.txt"; rmdir "$T" && echo "trava solta"; else echo "trava não é minha: $(cat "$T/dono.txt" 2>/dev/null)"; fi; exit 0; fi
MAX=${3:-530}; t0=$(date +%s)
while true; do
  if mkdir "$T" 2>/dev/null; then echo "O12J $2 (o12j, $(date +%H:%M:%S))" > "$T/dono.txt"; echo "PEGUEI $(date +%H:%M:%S)"; exit 0; fi
  [ $(( $(date +%s) - t0 )) -ge $MAX ] && { echo "OCUPADA: $(cat "$T/dono.txt" 2>/dev/null)"; exit 1; }
  sleep 3
done
