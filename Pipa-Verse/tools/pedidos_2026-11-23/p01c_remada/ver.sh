#!/bin/sh
# P01c: mede entrada+saída e emendas e mostra o essencial
cd "$(dirname "$0")"
python mcp_send.py medir_depois_es.py 900 > cadeia_medir_depois_es.py.txt 2>&1; python mcp_send.py emendas_medir.py 600 > cadeia_emendas_medir.py.txt 2>&1
python conferir.py | grep -A1 "sai \|entra " | grep -v antes | cut -c1-560
awk '/xl_remar_sai_v2/{f=1} f' cadeia_medir_depois_es.py.txt | sed -n 3,10p | cut -c1-200
grep -A1 "^_v2 laço→saída" cadeia_emendas_medir.py.txt | tail -1 | cut -c1-520
grep TREMOR cadeia_medir_depois_es.py.txt | cut -c1-250
python mcp_send.py diag_ls.py 120 | grep "^xl_remar_sai" | cut -c1-110
