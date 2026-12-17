#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 9
mkdir .trava_unity 2>/dev/null || exit 2
echo "1B-pipas-remover (apagar 2 varetas) $(date '+%F %T')" > .trava_unity/dono.txt
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "EM PLAY: $r"; soltar; exit 1; }
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(grep -c "error CS" "$L")
bash rs.sh p3v_apagar.cs 200 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do r=$(bash rs.sh estado.cs 120); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done
echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
n=$(grep -c "error CS" "$L"); echo "error CS novos: $((n-n0))"
soltar
