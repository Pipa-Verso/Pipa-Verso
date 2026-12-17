#!/bin/bash
# 26/11/2026 (P04 SENTAR): junta na minha cópia (sentar/<arquivo>) o que OUTRO agente deixou em Assets desde o HEAD (ver juntar_outros.py).
# Uso: juntar_outros.sh <caminho relativo em Scripts> <cópia minha> <saída>. Sai 1 se a mudança dele não encaixar (aí é à mão).
set -u
rm -f "$3"
python -I "$(dirname "$0")/juntar_outros.py" "$1" "$2" "$3" ${4:-}
