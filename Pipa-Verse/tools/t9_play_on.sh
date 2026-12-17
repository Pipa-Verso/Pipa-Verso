#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_20-10/T9/save_$1; mkdir -p $B; cp "$SV/jogador.json" "$SV/jogador.json.bak" $B/ 2>/dev/null; ls $B
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
until bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False"; do sleep 5; done
for s in fundo_on.cs continuar_sem_gravar.cs fundo_on.cs; do bash rs.sh $s 60 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; sleep 3; done
