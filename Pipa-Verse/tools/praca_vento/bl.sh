#!/bin/sh
# Manda um .py para o Blender aberto na tela (tools/praca_vento/blender_fila.py) e mostra a saída.
# Uso: tools/praca_vento/bl.sh arquivo.py [espera_max_s]
DIR="$(cd "$(dirname "$0")" && pwd)/fila"
mkdir -p "$DIR"
NOME="$(date +%s%N)_$(basename "$1")"
cp "$1" "$DIR/$NOME.tmp" && mv "$DIR/$NOME.tmp" "$DIR/$NOME"
MAX=${2:-60}
i=0
while [ ! -f "$DIR/${NOME%.py}.txt" ] && [ $i -lt $((MAX*4)) ]; do sleep 0.25; i=$((i+1)); done
cat "$DIR/${NOME%.py}.txt" 2>/dev/null || echo "sem resposta em ${MAX}s"
