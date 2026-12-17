#!/bin/bash
# T7 Play 4: saudação + fala solta do Digo no balão (Praça do Vento), fotos logo depois de chegar perto.
source "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/prova_comum.sh"
TT="$TOOLS/pedidos_2026-12-12b/t7_sem_digo"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L")
rs sem_gravar.cs; rs play_on.cs; espera_play || exit 1; T0=$(date +%s); rs fundo_on.cs
sleep 25; rs t07_comecar.cs; sleep 30; rs t07_criar.cs 60; sleep 10
(cd "$TOOLS" && bash tel.sh "pos 735;0.4;36"); sleep 10; rs t07_digo.cs; rs t07_falando.cs
rs t07_frente_digo.cs; foto 30_digo_saudacao; rs t07_falando.cs; foto 31_digo_balao; sleep 2; foto 32_digo_fala_solta; rs t07_falando.cs; sleep 3; foto 33_digo_fala_solta2; rs t07_falando.cs
tail -n +$INI "$L" | grep -a -E "\[DigoPraca\]|\[VozDigo\]|\[Historia\]|\[Prologo\]|TutorialDigo|DesafioDigo|NullReference|Missing script" | sort | uniq -c > "$TT/log_play4.txt"; echo "log:"; cat "$TT/log_play4.txt"
rs parar_play.cs; tempo
