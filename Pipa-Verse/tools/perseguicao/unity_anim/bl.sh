#!/bin/sh
# Manda um .py para o MEU Blender (fila tools/perseguicao/unity_anim/fila) e mostra a saída. Uso: bl.sh arquivo.py [espera_s]
DIR="D:/Pipa Verse/Pipa-Verse/tools/perseguicao/unity_anim/fila"
NOME="$(date +%s%N)_$(basename "$1")"
cp "$1" "$DIR/$NOME.tmp" && mv "$DIR/$NOME.tmp" "$DIR/$NOME"
MAX=${2:-120}; i=0
while [ ! -f "$DIR/${NOME%.py}.txt" ] && [ $i -lt $((MAX*4)) ]; do sleep 0.25; i=$((i+1)); done
cat "$DIR/${NOME%.py}.txt" 2>/dev/null || echo "sem resposta em ${MAX}s"
