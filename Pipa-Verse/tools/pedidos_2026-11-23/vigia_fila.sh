#!/bin/bash
# Sai quando a 1ª linha da fila é um agente P0N e a trava está livre (aviso ao coordenador; NÃO pega a trava).
cd "/d/Pipa Verse/Pipa-Verse"
while true; do
  p=$(head -1 tools/.fila_unity.txt | tr -d '\r ')
  if [[ "$p" == P* ]] && [ ! -d tools/.trava_unity ]; then echo "VEZ DE $p ($(date +%H:%M))"; exit 0; fi
  sleep 90
done
