#!/bin/bash
# t04: espera t04 ser a 1ª linha da fila e a trava do Unity estar livre (não pega a trava; só avisa)
F="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/fila_trava.txt"; T="D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"
while true; do
  p=$(head -1 "$F" | tr -d '\r ')
  if [[ "$p" == "t04" && ! -d "$T" ]]; then echo "VEZ DO t04 $(date +%H:%M:%S)"; exit 0; fi
  if ! grep -q '^t04' "$F"; then echo "t04 SAIU DA FILA $(date +%H:%M:%S)"; exit 2; fi
  sleep 30
done
