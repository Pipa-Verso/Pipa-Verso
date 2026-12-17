#!/bin/bash
# entre os 2 Plays: limpar comparação, desfazer piores, aplicar sola
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada18_aplicar.log; echo "==== $(date +%T) rodada18 meio" >> $L
P=$(grep -ah "^T17_PIORES=" agentes_12-11/faseS/t17_andar_rodada14_clipes.txt | tail -1); echo "$P" >> $L
for n in $(echo "${P#T17_PIORES=}" | tr ',;|' '   '); do [[ "$n" =~ ^[a-z_0-9]+$ ]] && { echo "== desfazer $n" >> $L; bash agentes_12-11/t17_andar/rodada13_clipes/aplicar.sh desfazer $n >> $L 2>&1; }; done
echo "== limpar" >> $L; bash agentes_12-11/t17_andar/rodada13_clipes/aplicar.sh limpar >> $L 2>&1; echo "saida=$?" >> $L
echo "== sola" >> $L; bash agentes_12-11/t17_andar/rodada14_sola/aplicar.sh >> $L 2>&1; echo "saida=$?" >> $L
