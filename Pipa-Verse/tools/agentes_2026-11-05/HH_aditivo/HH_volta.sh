#!/bin/bash
# HH: entra na cidade, volta ao menu (mesmo processo, editor) e entra de novo. Uso: HH_volta.sh <1 Single|0 aditiva> <rotulo>
cd "D:/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; M=agentes_2026-11-05/HH_aditivo/medicoes; echo $1 > $M/HH_ab.txt
echo "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/ativacao-2026-11-05/HH_$2.png" > $M/foto.txt
bash rs.sh HH_ab.cs 30 | grep -o '"result":"[^"]*"'; bash rs.sh sem_gravar.cs 30 | grep -o '"result":"[^"]*"'
n0=$(wc -l < "$L"); bash ue.sh c/menuleve/play_abertura.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do sleep 4; tail -n +$n0 "$L" | grep -q "\[MenuLeve\] menu inicial" && break; done; sleep 5
for vez in 1 2; do n1=$(wc -l < "$L"); bash ue.sh c/menuleve/continuar.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 60); do sleep 4; tail -n +$n1 "$L" | grep -q "\[Ativacao\] FIM" && break; done; sleep 4
tail -n +$n1 "$L" | grep -a "\[Ativacao\] FIM\|integrada:\|descarregada\|movido" | cut -c1-200
if [ $vez = 1 ]; then n2=$(wc -l < "$L"); bash ue.sh c/HH_voltar.cs 30 | grep -o '"result":"[^"]*"'; for i in $(seq 1 30); do sleep 3; tail -n +$n2 "$L" | grep -q "\[MenuLeve\] menu inicial" && break; done; sleep 6; fi; done
sleep 6; bash rs.sh HH_conferir.cs 60 | grep -o '"result":"[^"]*"' | cut -c1-700; sleep 2; bash ue.sh c/stop.cs 30 | grep -o '"result":"[^"]*"'
diff -q $M/HH_single_novo_raizes.txt $M/HH_$2_raizes.txt && echo RAIZES_IGUAIS
