#!/bin/bash
# pt.sh "<ARG>"  -> roda play_teste.cs com o ARG
D="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-04/malhas-legiveis"; r=$(echo "$1" | tr ' .' '__')
sed "s/@ARG@/$1/g" "$D/play_teste.cs" > "$D/_pt_$r.cs"
cd "D:/Pipa Verse/Pipa-Verse/tools"; bash rs_web.sh "../../agentes_2026-11-04/malhas-legiveis/_pt_$r.cs" 120 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'
