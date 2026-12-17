#!/bin/bash
# t31 rodada 2 — desfaz SÓ os 3 trechos do patch_pecas.py (não copia arquivo inteiro por cima: preserva o que outros mudaram).
# Editor FORA do Play, com a trava do Unity.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
T=agentes_12-11/t31_manobras_bike2/rodada2; A=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "NAO: editor em Play"; exit 1; }
until mkdir agentes_12-11/travas/Bicicleta.cs 2>/dev/null; do echo "trava Bicicleta.cs ocupada"; sleep 5; done
until mkdir agentes_12-11/travas/GuidaoBike.cs 2>/dev/null; do echo "trava GuidaoBike.cs ocupada"; sleep 5; done
python $T/patch_pecas.py desfazer $A; ok=$?
rmdir agentes_12-11/travas/GuidaoBike.cs agentes_12-11/travas/Bicicleta.cs
[ $ok = 0 ] || { echo "falhou"; exit 1; }
for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 4; done
echo "DESFEITO $(date +%T) — conferir error CS no Editor.log"
