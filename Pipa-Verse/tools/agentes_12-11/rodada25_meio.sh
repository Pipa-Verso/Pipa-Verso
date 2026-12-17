#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada25_aplicar.log; echo "==== $(date +%T) rodada25 meio" >> $L
bash agentes_12-11/t17_andar/rodada21/aplicar.sh >> $L 2>&1; echo "saida=$?" >> $L
