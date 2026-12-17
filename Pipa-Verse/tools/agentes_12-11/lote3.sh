#!/bin/bash
# Lote 2: só patches de CÓDIGO, sem a trava do Unity (cada chamada rs.sh é atômica); só com play=False.
cd "D:/Pipa Verse/Pipa-Verse/tools"; A=agentes_12-11; L=$A/lote.log
comp(){ for i in $(seq 1 40); do e=$(bash rs.sh estado.cs 120 | grep -o 'compilando=[A-Za-z]*'); [ "$e" = "compilando=False" ] && break; sleep 5; done; echo "compilou $e" >> $L; }
run(){ echo "=== $1 $(date +%T)" >> $L
  for i in $(seq 1 60); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] && break; sleep 10; done
  [[ "$r" == *"play=False"* ]] || { echo "PLAY/COMPILANDO - pulei $1" >> $L; return; }
  eval "$2" >> $L 2>&1; echo "rc=$?" >> $L; }
run t17 "python $A/t17_andar/aplicar.py && comp"
run t19 "python -I $A/t19_bike_parede/aplicar.py && comp"
run t31 "python $A/t31_manobras_bike2/patch.py 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs' && comp"
run t30 "python $A/t30_texto_area/aplicar.py && comp"
run t32 "python $A/t32_sol_lua/aplicar_t32.py && comp"
run t27 "python $A/t27_noite/aplicar.py && comp"
run t33 "python $A/t33_duracao_dia/t33_aplicar.py && comp"
echo "=== FIM LOTE3 $(date +%T)" >> $L
