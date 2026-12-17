#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada19_aplicar.log; echo "==== $(date +%T) rodada19 meio" >> $L
echo "== reaplicar pegar_chao reacao_cair" >> $L; bash agentes_12-11/t17_andar/rodada15/aplicar.sh reaplicar pegar_chao reacao_cair >> $L 2>&1; echo "saida=$?" >> $L
