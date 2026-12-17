#!/bin/sh
# P01c: cadeia completa com o avatar calçado (gera, mede, pente fino). Para se existir tools/.PARAR_MEMORIA.
cd "$(dirname "$0")"
passo() { if [ -e ../../.PARAR_MEMORIA ]; then echo "PARAR_MEMORIA: parei antes de $1"; exit 3; fi; echo "== $1 $(date +%H:%M:%S)"; python mcp_send.py "$1" 6000 > "cadeia_$1.txt" 2>&1; tail -3 "cadeia_$1.txt" | cut -c1-300; }
passo rodar_remar.py; passo rodar_entra_sai.py; passo rodar_andar.py
passo medir_depois.py; passo medir_depois_es.py; passo medir_andar.py; passo emendas.py; passo pente_fino.py
echo "== fim $(date +%H:%M:%S)"
