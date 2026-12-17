#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
R(){ python -c "import sys;open('ue/rs/t07_p_tmp.cs','w',encoding='utf-8').write(open('ue/rs/'+sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]))" "$1" "$2"; timeout 60 bash rs.sh t07_p_tmp.cs 40 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -1; }
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_29-10/t07/save_fps; mkdir -p $B; cp "$SV/jogador.json" "$SV/jogador.json.bak" $B/
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
until bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False"; do sleep 5; done; sleep 8
bash rs.sh fundo_on.cs 60 | grep -o '"result":"[^"]*"'; sleep 3
for i in 1 2 3 4 5; do r=$(bash rs.sh inicio_rs.cs 60 | grep -o '"result":"[^"]*"'); echo "$r"; echo "$r" | grep -q "no jogo" && break; sleep 4; done
sleep 3; bash rs.sh t30_sol_volta.cs 60 | grep -o '"result":"[^"]*"'; bash rs.sh fundo_on.cs 60 | grep -o '"result":"[^"]*"'; sleep 20
for rod in 1 2; do
R t30_tel.cs "577;118"; sleep 15; R t07x_fps.cs final${rod}_print40; sleep 10
R t30_tel.cs "-60;-30"; sleep 15; R t07x_fps.cs final${rod}_vila; sleep 10
R t30_tel.cs "20;300"; sleep 15; R t07x_fps.cs final${rod}_laje; sleep 10
done
bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'
until bash rs.sh so_play.cs 30 | grep -q "play=False"; do sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; cp $B/jogador.json.bak "$SV/jogador.json.bak"; cmp $B/jogador.json "$SV/jogador.json" && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo SAVE_OK
bash rs.sh com_gravar.cs 60 | grep -o '"result":"[^"]*"'
cat agentes_29-10/t07/fps_final*.txt
