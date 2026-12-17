#!/bin/bash
# t31: aplica o Pedalar.cs preparado (só se o do Assets ainda é o "antes"), recompila e confere erros
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=agentes_12-11/t31_manobras_bike2; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs"
mkdir agentes_12-11/travas/Pedalar.cs || { echo "trava do arquivo ocupada"; exit 3; }
trap 'rmdir agentes_12-11/travas/Pedalar.cs' EXIT
cp "$S" $D/antes_aplicar_Pedalar.cs
r=$(bash rs.sh so_play.cs 50); echo "$r"; [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || exit 1
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
python $D/patch.py "$S" || exit 5
bash rs.sh refresh_simples.cs 120 | grep -o '"result":"[^"]*"' 
for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 50 2>&1); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done; echo "$r" | grep -o 'play=[^"]*'
tail -n +$n0 "$L" | grep "error CS" | head -5; echo "fim_aplicar"
