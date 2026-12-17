#!/bin/sh
# Manda um .py para o Blender da etapa 4 (fila_etapa4.py) e mostra a saída. Uso: bl.sh arquivo.py [espera_max_s]
DIR="D:/Pipa Verse/Pipa-Verse/tools/chuva/etapa4/fila"
NOME="$(date +%s%N)_$(basename "$1")"
cp "$1" "$DIR/$NOME.tmp" && mv "$DIR/$NOME.tmp" "$DIR/$NOME"
MAX=${2:-120}; i=0
while [ ! -f "$DIR/${NOME%.py}.txt" ] && [ $i -lt $((MAX*4)) ]; do sleep 0.25; i=$((i+1)); done
cat "$DIR/${NOME%.py}.txt" 2>/dev/null || echo "sem resposta em ${MAX}s"
