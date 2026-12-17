#!/bin/bash
# t19 rodada 3 — desfaz SÓ a linha do patch_queda.py (não copia o arquivo inteiro: preserva t02/t03/t31). Editor FORA do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
T=agentes_12-11/t19_bike_parede/rodada3; A=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "NAO: editor em Play"; exit 1; }
until mkdir agentes_12-11/travas/Pedalar.cs 2>/dev/null; do echo "trava Pedalar.cs ocupada"; sleep 5; done
python $T/patch_queda.py desfazer $A; ok=$?
rmdir agentes_12-11/travas/Pedalar.cs
[ $ok = 0 ] || { echo "falhou"; exit 1; }
for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 4; done
echo "DESFEITO $(date +%T) — conferir error CS no Editor.log"
