#!/bin/bash
# t30run.sh arquivo.cs ARG NOME timeout -> espera sair do Play e roda
cd "D:/Pipa Verse/Pipa-Verse/tools"
until bash rs.sh so_play.cs 30 2>&1 | grep -q 'play=False'; do sleep 8; done
python -c "import sys;open('ue/rs/t30_run2_tmp.cs','w',encoding='utf-8').write(open('ue/rs/'+sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]).replace('@NOME@',sys.argv[3]))" "$1" "$2" "$3"
timeout $(( $4 + 30 )) bash rs.sh t30_run2_tmp.cs $4 2>&1 | grep -o '"result":"[^"]*"\|error[^,]*' | head -3
