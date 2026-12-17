#!/bin/bash
# Rodada 5 — APLICAR (coordenador, com a trava, FORA do Play). Para no primeiro que falhar.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada5_aplicar.log; echo "==== $(date +%T) rodada5" >> $L
for s in t02_manobras_bike1/rodada5_pose/aplicar.sh t02_manobras_bike1/rodada5_devagar_em_pe/aplicar.sh nevoa_altura/aplicar.sh t25_predios/rodada5/aplicar.sh t35_cerca/rodada4/aplicar.sh; do
  echo "== $(date +%T) $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L
done
grep -q "^APLICADO" agentes_12-11/t35_cerca/rodada4/base4_aplicar.txt 2>/dev/null && touch agentes_12-11/faseF/t35_aplicado
grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" | sed 's/^/error CS no Editor.log (total): /' >> $L
