#!/bin/bash
# HH (05/11/2026): uma medição da ativação no editor. Uso: HH_medir.sh <1 = Single (antes) | 0 = aditiva> <rotulo> [prof]
cd "D:/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; M=agentes_2026-11-05/HH_aditivo/medicoes
echo "$1" > $M/HH_ab.txt
echo "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/ativacao-2026-11-05/HH_$2.png" > $M/foto.txt
bash rs.sh HH_ab.cs 30 | grep -o '"result":"[^"]*"'
bash rs.sh sem_gravar.cs 30 | grep -o '"result":"[^"]*"'
n0=$(wc -l < "$L"); bash ue.sh c/menuleve/play_abertura.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do sleep 4; tail -n +$n0 "$L" | grep -q "\[MenuLeve\] menu inicial" && break; done
sleep 6; [ "$3" = prof ] && bash rs.sh FF_prof_on.cs 30 | grep -o '"result":"[^"]*"'; n0=$(wc -l < "$L"); bash ue.sh c/menuleve/continuar.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do sleep 4; tail -n +$n0 "$L" | grep -q "\[Ativacao\] FIM" && break; done
sleep 3; tail -n +$n0 "$L" | grep "\[Ativacao\]\|\[MenuLeve\]\|\[Animais\]\|\[PovoarArena\]\|DIGO_NOVO\|Exception\|error CS\|There are 2 audio" > $M/editor_$2.txt
[ "$3" = prof ] && FF_SAIDA="D:/Pipa Verse/Pipa-Verse/tools/$M/prof_$2.txt" bash rs.sh FF_prof_dump.cs 280 | grep -o '"result":"[^"]*"' | cut -c1-200
sleep 8; bash rs.sh HH_conferir.cs 60 | grep -o '"result":"[^"]*"' > $M/conferir_$2.txt; sleep 2
bash ue.sh c/stop.cs 30 | grep -o '"result":"[^"]*"'
grep "FIM\|integrada:\|descarregada\|movido\|Exception" $M/editor_$2.txt; cat $M/conferir_$2.txt
