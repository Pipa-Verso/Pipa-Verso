#!/bin/bash
# t30fp.sh "ARG"  -> t30_foto_play em Play
cd "D:/Pipa Verse/Pipa-Verse/tools"
python -c "import sys;open('ue/rs/t30_fp_tmp.cs','w',encoding='utf-8').write(open('ue/rs/t30_foto_play.cs',encoding='utf-8').read().replace('@ARG@',sys.argv[1]))" "$1"
timeout 60 bash rs.sh t30_fp_tmp.cs 40 2>&1 | grep -o '"result":"[^"]*"\|error[^,]*' | head -2
