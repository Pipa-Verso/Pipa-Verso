#!/bin/sh
cd "$(dirname "$0")"
passo() { if [ -e ../../.PARAR_MEMORIA ]; then echo "PARAR_MEMORIA: parei antes de $1"; exit 3; fi; echo "== $1 $(date +%H:%M:%S)"; python mcp_send.py "$1" 6000 > "cadeia_$1.txt" 2>&1; grep "braço\|GERADO\|ERRO\|line \|Error" "cadeia_$1.txt" | cut -c1-300 | tail -6; }
for s in "$@"; do passo $s; done
echo "== fim $(date +%H:%M:%S)"
