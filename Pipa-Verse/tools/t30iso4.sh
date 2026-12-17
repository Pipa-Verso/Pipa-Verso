#!/bin/bash
# t30base.sh prefixo "caminho1|caminho2" [pasta]
cd "D:/Pipa Verse/Pipa-Verse/tools"
P="${3:-D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/fotos}"; mkdir -p "$P"
python -c "import sys;open('ue/rs/t30_fi_tmp.cs','w',encoding='utf-8').write(open('ue/rs/t30_foto_iso4.cs',encoding='utf-8').read().replace('@ARG@',sys.argv[1]))" "$P|$1|$2"
timeout 300 bash rs.sh t30_fi_tmp.cs 280 2>&1 | grep -o '"result":"[^"]*"\|error[^,]*' | head -3
