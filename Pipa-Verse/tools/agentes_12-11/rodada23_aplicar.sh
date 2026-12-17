#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada23_aplicar.log; echo "==== $(date +%T) rodada23" >> $L
echo "== t17 r19" >> $L; bash agentes_12-11/t17_andar/rodada19/aplicar.sh >> $L 2>&1; echo "saida=$?" >> $L
