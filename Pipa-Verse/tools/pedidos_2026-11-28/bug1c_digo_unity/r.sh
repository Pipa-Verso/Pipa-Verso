#!/bin/bash
# BUG1C: r <script.cs em ue/rs ou caminho> [ARG] — roda no editor (rs_in.sh, com Input System) e mostra só o resultado
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity
f="$1"; [[ "$f" != /* ]] && { [ -f "$D/$f" ] && f="$D/$f" || f="ue/rs/$f"; }
python -c "import sys;open(sys.argv[3],'w',encoding='utf-8').write(open(sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]))" "$f" "${2:-}" "$D/_tmp.cs"
timeout 150 bash rs_in.sh "/d/Pipa Verse/Pipa-Verse/tools/$D/_tmp.cs" 120 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3
echo "  mem: $(tail -1 vigia_maquina/vigia_maquina.log | grep -o 'livre=[0-9,]*GB')"
