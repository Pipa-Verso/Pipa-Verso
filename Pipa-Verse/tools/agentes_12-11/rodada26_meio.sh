#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada26_aplicar.log; echo "==== $(date +%T) rodada26 escolher" >> $L
bash agentes_12-11/t17_andar/rodada16/aplicar.sh escolher >> $L 2>&1; echo "saida=$?" >> $L
