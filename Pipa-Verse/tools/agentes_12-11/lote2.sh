#!/bin/bash
# Lote 2: só patches de CÓDIGO, sem a trava do Unity (cada chamada rs.sh é atômica); só com play=False.
cd "D:/Pipa Verse/Pipa-Verse/tools"; A=agentes_12-11; L=$A/lote.log
comp(){ for i in $(seq 1 40); do e=$(bash rs.sh estado.cs 120 | grep -o 'compilando=[A-Za-z]*'); [ "$e" = "compilando=False" ] && break; sleep 5; done; echo "compilou $e" >> $L; }
run(){ echo "=== $1 $(date +%T)" >> $L
  for i in $(seq 1 60); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] && break; sleep 10; done
  [[ "$r" == *"play=False"* ]] || { echo "PLAY/COMPILANDO - pulei $1" >> $L; return; }
  eval "$2" >> $L 2>&1; echo "rc=$?" >> $L; }
run t29 "bash $A/t29_planar_rabiola/aplicar.sh"
run t13 "bash $A/t13_pipa_mouse/aplicar.sh"
run t11 "bash $A/t11_pipas_tremendo/aplicar.sh"
run t03 "python $A/t03_re_bike/aplicar.py && comp"
run t02 "bash $A/t02_manobras_bike1/aplicar.sh"
run t08 "python $A/t08_npcs_voando/patch_pes.py && comp"
run t36 "bash $A/t36_resolucao/aplicar.sh"
run t04 "bash $A/t04_nado/aplicar.sh"
run t15 "bash $A/t15_npcs_noite/aplicar.sh"
echo "=== FIM LOTE2 $(date +%T)" >> $L
