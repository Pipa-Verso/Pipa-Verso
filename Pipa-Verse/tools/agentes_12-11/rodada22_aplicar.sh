#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada22_aplicar.log; echo "==== $(date +%T) rodada22" >> $L
echo "== t17 r18" >> $L; bash agentes_12-11/t17_andar/rodada18/aplicar.sh >> $L 2>&1; echo "saida=$?" >> $L
