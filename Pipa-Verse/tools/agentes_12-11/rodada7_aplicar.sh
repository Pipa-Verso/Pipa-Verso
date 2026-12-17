#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada7_aplicar.log; echo "==== $(date +%T) rodada7" >> $L
P=""; [ -f agentes_12-11/faseH/parado_aprovado ] && P=t02_manobras_bike1/rodada6_parado/aplicar.sh
for s in t02_manobras_bike1/rodada7/aplicar.sh $P; do
  echo "== $(date +%T) $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L
done
