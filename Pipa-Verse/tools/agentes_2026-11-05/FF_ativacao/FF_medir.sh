#!/bin/bash
# FF (05/11/2026): uma medição da ativação no editor. Uso: FF_medir.sh <0|1 (1 = fila desligada = antes)> <rotulo>
cd "D:/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; M=agentes_2026-11-05/FF_ativacao/medicoes
echo "$1" > $M/FF_ab.txt
bash rs.sh FF_ab.cs 30 | grep -o '"result":"[^"]*"'
bash rs.sh sem_gravar.cs 30 | grep -o '"result":"[^"]*"'
n0=$(wc -l < "$L"); bash ue.sh c/menuleve/play_abertura.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do sleep 4; tail -n +$n0 "$L" | grep -q "\[MenuLeve\] menu inicial" && break; done
sleep 6; [ "$3" = prof ] && bash rs.sh FF_prof_on.cs 30 | grep -o '"result":"[^"]*"'; n0=$(wc -l < "$L"); bash ue.sh c/menuleve/continuar.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do sleep 4; tail -n +$n0 "$L" | grep -q "\[Ativacao\] FIM" && break; done
sleep 3; tail -n +$n0 "$L" | grep "\[Ativacao\]" > $M/editor_$2.txt
[ "$3" = prof ] && FF_SAIDA="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/FF_ativacao/medicoes/prof_$2.txt" bash rs.sh FF_prof_dump.cs 280 | grep -o '"result":"[^"]*"' | cut -c1-200
bash ue.sh c/stop.cs 30 | grep -o '"result":"[^"]*"'
grep "FIM\|DESLIGADA\|integrada:" $M/editor_$2.txt
