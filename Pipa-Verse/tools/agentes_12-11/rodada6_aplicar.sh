#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada6_aplicar.log; echo "==== $(date +%T) rodada6" >> $L
for s in t02_manobras_bike1/rodada6/aplicar.sh nevoa_altura/rodada6/aplicar.sh; do
  echo "== $(date +%T) $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L
done
