#!/bin/bash
# 19/10/2026 — instala a correção do PesNoChaoNpc (só com a vaga do Unity e Play desligado). Backup já em backup/.
cd "/d/Pipa Verse/Pipa-Verse/tools"
r=$(bash rs.sh so_play.cs 60 | grep -o '"result":"[^"]*"'); echo "$r"
echo "$r" | grep -q "play=False compilando=False" || { echo "ABORTADO: Play ligado ou compilando"; exit 1; }
cp npc_chao/novo/PesNoChaoNpc.cs ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh "D:/Pipa Verse/Pipa-Verse/tools/chuva/etapa5/refresh_etapa5.cs" 120 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do r=$(bash rs.sh so_play.cs 60 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "compilando=False" && [ $i -gt 2 ] && break; done
tail -n +$n0 "$L" | grep "error CS" | head -20 || true
echo "instalado"
