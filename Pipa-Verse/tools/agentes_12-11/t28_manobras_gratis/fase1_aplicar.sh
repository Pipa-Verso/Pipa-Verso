#!/bin/bash
# t28: aplica (com trava, fora do Play) e recompila
cd "D:/Pipa Verse/Pipa-Verse/tools"
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; D=agentes_12-11/t28_manobras_gratis
r=$(bash rs.sh so_play.cs 50); echo "$r"; [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || exit 1
cp $D/novo/ManobrasGratis.cs "$S/Historia/ManobrasGratis.cs" && python $D/aplicar.py "$S" || exit 2
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L"); echo "linhas_log_antes=$n0" > $D/log_n0.txt
bash rs.sh refresh_simples.cs 120
