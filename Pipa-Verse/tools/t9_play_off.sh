#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_20-10/T9/save_$1
sed "s/@ARG@/fim/" ue/rs/t9_cam_tpl.cs > ue/rs/t9_cam.cs; bash rs.sh t9_cam.cs 30 | grep -o '"result":"[^"]*"'
bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'
until bash rs.sh so_play.cs 30 | grep -q "play=False"; do sleep 3; done
cp $B/jogador.json "$SV/jogador.json"; [ -f $B/jogador.json.bak ] && cp $B/jogador.json.bak "$SV/jogador.json.bak"
cmp $B/jogador.json "$SV/jogador.json" && echo save_ok; [ -f $B/jogador.json.bak ] && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo bak_ok
bash rs.sh com_gravar.cs 30 | grep -o '"result":"[^"]*"'
