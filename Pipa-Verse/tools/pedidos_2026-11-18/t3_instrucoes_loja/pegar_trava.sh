#!/bin/bash
# espera e pega a trava do Unity (tarefa 3)
cd "D:/Pipa Verse/Pipa-Verse/tools"
for i in $(seq 1 400); do
  if mkdir .trava_unity 2>/dev/null; then echo "agente T3 (instrucoes da loja) $(date +%H:%M)" > .trava_unity/dono.txt; echo "PEGOU $(date +%T)"; exit 0; fi
  sleep 30
done
echo "NAO PEGOU"; exit 1
