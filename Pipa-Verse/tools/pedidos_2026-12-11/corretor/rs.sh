#!/bin/bash
# rs.sh <arquivo.cs> [timeout] [ARG] — atalho para tools/rs.sh; ARG substitui @ARG@ numa cópia temporária
D="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/corretor"; F="$1"
if [ -n "$3" ]; then sed "s#@ARG@#$3#g" "$D/$1" > "$D/_tmp_${1}"; F="_tmp_${1}"; fi
bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" "$D/$F" "${2:-120}" 2>&1 | grep -o '"result":".*"}\s\|"result":".*"$\|"error":"[^"]*"\|error CS[^"]*' | head -5
