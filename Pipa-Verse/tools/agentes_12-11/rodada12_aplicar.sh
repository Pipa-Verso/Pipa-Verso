#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada12_aplicar.log; echo "==== $(date +%T) rodada12" >> $L
for s in t02_manobras_bike1/rodada11/aplicar.sh; do echo "== $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L; done
