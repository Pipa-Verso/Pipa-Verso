#!/bin/bash
# t02 FASE A: aplica (fora do Play) + compila + confere error CS. Uso: bash aplicar.sh (de qualquer pasta)
cd "D:/Pipa Verse/Pipa-Verse/tools"
D=agentes_12-11/t02_manobras_bike1
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
until mkdir agentes_12-11/travas/Pedalar.cs 2>/dev/null; do echo "trava Pedalar.cs ocupada"; sleep 5; done
cp ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs $D/antes/Pedalar_na_hora_$(date +%H%M).cs
python $D/aplicar.py; ok=$?
rmdir agentes_12-11/travas/Pedalar.cs
[ $ok = 0 ] || { echo "falhou aplicar"; exit 1; }
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
for i in $(seq 1 30); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "$s"; [[ "$s" == "compilando=False" ]] && break; sleep 4; done
tail -n +$n0 "$L" | grep "error CS" | head -10; echo "erros CS: $(tail -n +$n0 "$L" | grep -c 'error CS')"
