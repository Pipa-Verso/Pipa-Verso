#!/bin/bash
# T07 desempenho: Play de medição. $1 = antes|depois
cd "D:/Pipa Verse/Pipa-Verse/tools"; E=$1
R(){ python -c "import sys;open('ue/rs/t07_p_tmp.cs','w',encoding='utf-8').write(open('ue/rs/'+sys.argv[1],encoding='utf-8').read().replace('@ARG@',sys.argv[2]))" "$1" "$2"; timeout 60 bash rs.sh t07_p_tmp.cs 40 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -1; }
F(){ R t30_foto_play2.cs "set $2"; sleep 2; R t30_foto_play2.cs "foto T07/perf_${E}_$1"; sleep 2; }
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_29-10/t07/save_$E; mkdir -p $B; cp "$SV/jogador.json" "$SV/jogador.json.bak" $B/
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
until bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False"; do sleep 5; done; sleep 8
bash rs.sh fundo_on.cs 60 | grep -o '"result":"[^"]*"'; sleep 3
for i in 1 2 3 4 5; do r=$(bash rs.sh inicio_rs.cs 60 | grep -o '"result":"[^"]*"'); echo "$r"; echo "$r" | grep -q "no jogo" && break; sleep 4; done
sleep 3; bash rs.sh t30_sol_volta.cs 60 | grep -o '"result":"[^"]*"'; bash rs.sh fundo_on.cs 60 | grep -o '"result":"[^"]*"'; sleep 4
# ponto 1: print 40 (câmera do jogo atrás do jogador, sem mexer)
R t30_tel.cs "577;118"; sleep 8; R t07x_fps.cs ${E}_print40; sleep 7
# ponto 2: meio da Vila
R t30_tel.cs "-60;-30"; sleep 8; R t07x_fps.cs ${E}_vila; sleep 7
# ponto 3: meio da favela Laje Nova
R t30_tel.cs "20;300"; sleep 8; R t07x_fps.cs ${E}_laje; sleep 7
# prints de perto (facetamento) — sobrado Praca_Casa1 a 5, 15 e 30 m; casa da favela a 8, 18 e 32 m
R t30_tel.cs "570;80"; sleep 5
F praca_5m  "574.5;1.7;80;582;3.5;80"
F praca_15m "565;2.5;80;582;3.5;80"
F praca_30m "550;4;80;582;3.5;80"
R t30_tel.cs "101.8;262"; sleep 5
F favela_8m  "101.8;2;263.5;101.8;4;252"
F favela_18m "101.8;3;273.5;101.8;4;252"
F favela_32m "101.8;5;287;101.8;4;252"
F favela_longe_vila "-60;20;100;60;8;300"
R t30_foto_play2.cs fim
bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'
until bash rs.sh so_play.cs 30 | grep -q "play=False"; do sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; cp $B/jogador.json.bak "$SV/jogador.json.bak"; cmp $B/jogador.json "$SV/jogador.json" && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo SAVE_OK
bash rs.sh com_gravar.cs 60 | grep -o '"result":"[^"]*"'
cat agentes_29-10/t07/tris_${E}_*.txt agentes_29-10/t07/fps_${E}_*.txt
