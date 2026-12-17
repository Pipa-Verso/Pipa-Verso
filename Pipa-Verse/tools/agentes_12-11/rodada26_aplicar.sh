#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada26_aplicar.log; echo "==== $(date +%T) rodada26 (Eduardo aprovou montar + 7 clipes 16/11)" >> $L
for s in t02_manobras_bike1/rodada17_pose/aplicar.sh t02_manobras_bike1/rodada16_montar/aplicar.sh t17_andar/rodada17_blender/aplicar.sh; do echo "== $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L; done
echo "== t17 rodada16 preparar" >> $L; bash agentes_12-11/t17_andar/rodada16/aplicar.sh preparar >> $L 2>&1; echo "saida=$?" >> $L
