#!/bin/sh
# P01c: manda um .py para o Blender aberto (fila própria tools/pedidos_2026-11-23/p01c_remada/fila) e mostra a saída.
DIR="$(cd "$(dirname "$0")" && pwd)/fila"
NOME="$(date +%s%N)_$(basename "$1")"
cp "$1" "$DIR/$NOME.tmp" && mv "$DIR/$NOME.tmp" "$DIR/$NOME"
MAX=${2:-60}
i=0
while [ ! -f "$DIR/${NOME%.py}.txt" ] && [ $i -lt $((MAX*2)) ]; do sleep 0.5; i=$((i+1)); done
cat "$DIR/${NOME%.py}.txt" 2>/dev/null || echo "sem resposta em ${MAX}s"
