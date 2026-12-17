#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada24_aplicar.log; echo "==== $(date +%T) rodada24" >> $L
echo "== t17 r20" >> $L; bash agentes_12-11/t17_andar/rodada20/aplicar.sh >> $L 2>&1; echo "saida=$?" >> $L
