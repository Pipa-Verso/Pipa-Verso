#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada8_aplicar.log; echo "==== $(date +%T) rodada8" >> $L
for s in t17_andar/rodada6_andar/aplicar.sh t02_manobras_bike1/rodada8/aplicar.sh; do
  echo "== $(date +%T) $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L
done
