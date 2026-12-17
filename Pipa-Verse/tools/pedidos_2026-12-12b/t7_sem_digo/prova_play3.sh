#!/bin/bash
# T7 Play 3: Digo na Praça do Vento (jogo novo): vai para a praça quando ninguém vê, saudação + fala solta no balão ao chegar perto.
source "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/prova_comum.sh"
TT="$TOOLS/pedidos_2026-12-12b/t7_sem_digo"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L")
rs sem_gravar.cs; rs play_on.cs; espera_play || exit 1; T0=$(date +%s); rs fundo_on.cs
sleep 25; rs t07_comecar.cs; sleep 30; rs t07_criar.cs 60; sleep 10
for p in "735;0.4;36" "815;0.4;36" "775;0.4;-5" "775;0.4;77"; do (cd "$TOOLS" && bash tel.sh "pos $p"); sleep 10; r=$(rs t07_digo.cs); echo "$r"; echo "$r" | grep -q "digo=(7[0-9][0-9]" && break; done
tempo; d=$(rs t07_digo.cs | grep -o "digo=([^)]*)" | tr -d 'digo=()' ); echo "Digo em $d"
x=$(echo "$d" | cut -d, -f1 | tr -d ' '); z=$(echo "$d" | cut -d, -f3 | tr -d ' ')
(cd "$TOOLS" && bash tel.sh "pos $(python -c "print(f'{float(\"$x\")-6:.1f};0.4;{float(\"$z\"):.1f}')")"); sleep 2; rs t07_digo.cs; foto 20_digo_praca_perto; sleep 3; foto 21_digo_balao; sleep 3; foto 22_digo_balao2; rs t07_digo.cs
tail -n +$INI "$L" | grep -a -E "\[DigoPraca\]|\[Historia\]|\[Prologo\]|TutorialDigo|DesafioDigo|NullReference|Missing script" | sort | uniq -c > "$TT/log_play3.txt"; echo "log:"; cat "$TT/log_play3.txt"
rs parar_play.cs; tempo
