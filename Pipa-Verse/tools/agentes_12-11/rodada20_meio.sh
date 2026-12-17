#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada20_aplicar.log; echo "==== $(date +%T) rodada20 depois" >> $L
echo "== escolher" >> $L; bash agentes_12-11/t17_andar/rodada16/aplicar.sh escolher >> $L 2>&1; echo "saida=$?" >> $L
