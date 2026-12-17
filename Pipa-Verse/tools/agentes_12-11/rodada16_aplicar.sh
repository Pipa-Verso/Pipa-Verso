#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada16_aplicar.log; echo "==== $(date +%T) rodada16" >> $L
for s in t02_manobras_bike1/rodada15_montar/aplicar.sh t17_andar/rodada12_degraus/aplicar.sh t17_andar/rodada12_clipes/aplicar.sh; do echo "== $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L; done
