#!/bin/bash
# T30: só AVISA quando T30 é o 1º da fila (tools/.fila_unity.txt) e a trava do Unity está livre. NÃO pega a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"
for i in $(seq 1 2000); do
  if [ "$(head -1 "$T/.fila_unity.txt" | tr -d '\r ')" = "T30" ] && [ ! -d "$T/.trava_unity" ]; then echo "VEZ DO T30 $(date +%T)"; exit 0; fi
  sleep 10
done; echo "DESISTI $(date +%T)"
