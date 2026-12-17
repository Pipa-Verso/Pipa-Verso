#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
bash t29v.sh fim | grep -o '"result":"[^"]*"'; bash rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'
for i in $(seq 1 20); do bash rs.sh so_play.cs 30 | grep -q "play=False" && break; sleep 3; done
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_21-10/T29_carros/save_bk_29-10
cp $B/jogador.json "$SV/jogador.json"; cp $B/jogador.json.bak "$SV/jogador.json.bak"; cmp $B/jogador.json "$SV/jogador.json" && cmp $B/jogador.json.bak "$SV/jogador.json.bak" && echo SAVE_OK
bash rs.sh com_gravar.cs 60 | grep -o '"result":"[^"]*"'; rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo TRAVA_SOLTA
