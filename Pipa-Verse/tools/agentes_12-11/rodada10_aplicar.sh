#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada10_aplicar.log; echo "==== $(date +%T) rodada10" >> $L
for s in t17_andar/rodada7_andar/aplicar.sh t02_manobras_bike1/rodada10/aplicar.sh; do echo "== $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L; done
