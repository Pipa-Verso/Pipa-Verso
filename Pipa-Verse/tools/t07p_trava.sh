#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
until mkdir .trava_unity 2>/dev/null; do sleep 15; done; echo "T07 desempenho (agente T30 29/10) Play de medição $1 $(date +%H:%M)" > .trava_unity/dono.txt
until bash rs.sh so_play.cs 30 | grep -q "play=False compilando=False"; do sleep 5; done; date; bash t07p_play.sh $1 2>&1; rm -f .trava_unity/dono.txt; rmdir .trava_unity; date
