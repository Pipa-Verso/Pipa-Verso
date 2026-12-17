#!/bin/bash
# o12l (cópia do o12prova_rs.sh): roda tools/ue/rs/<arquivo.cs> trocando @ARG@ pelo 2º argumento (cópia em tools/ue/rs/_o12l_tmp.cs)
F="D:/Pipa Verse/Pipa-Verse/tools/ue/rs/$1"; A="$2"; T="${3:-120}"
python -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]);open(sys.argv[3],'w',encoding='utf-8').write(s)" "$F" "$A" "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/_o12l_tmp.cs"
bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" _o12l_tmp.cs $T 2>&1 | grep -o '"result":"[^"]*"\|"diagnostics":\[[^]]*[a-z][^]]*\]' | sed 's/\r\n/\n/g;s/\n/\n/g'
