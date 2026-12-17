#!/bin/bash
# o12f: espera a trava do Unity (sem forçar) e pega; $1 = o que vai fazer
T="D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"
for i in $(seq 1 5400); do
  if mkdir "$T" 2>/dev/null; then echo "o12f streaming_editor $(date) ($1)" > "$T/dono.txt"; echo "PEGUEI $(date)"; exit 0; fi
  sleep 2
done
echo "não consegui em 3 h: $(cat "$T/dono.txt" 2>/dev/null)"; exit 1
