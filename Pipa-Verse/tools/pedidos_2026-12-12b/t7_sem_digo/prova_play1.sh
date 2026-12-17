#!/bin/bash
# T7 Play 1: JOGO NOVO (menu "Começar" -> criação -> cidade), sem gravar; Digo na Praça do Vento; log sem história.
source "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/prova_comum.sh"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L")
rs sem_gravar.cs; rs play_on.cs; espera_play || exit 1; T0=$(date +%s); rs fundo_on.cs
sleep 25; foto 01_menu
rs t07_comecar.cs; sleep 30; foto 02_criacao
rs t07_criar.cs 60; sleep 20; rs t07_digo.cs; foto 03_cidade_jogo_novo
(cd "$TOOLS" && bash tel.sh "pos 735;0.4;36") ; sleep 12; rs t07_digo.cs
(cd "$TOOLS" && bash tel.sh "pos 769;0.4;36") ; sleep 3; rs t07_digo.cs; foto 04_digo_praca
sleep 6; foto 05_digo_balao; rs t07_digo.cs
tempo
tail -n +$INI "$L" | grep -a -E "\[Historia\]|\[Prologo\]|cap01|TutorialDigo|DesafioDigo|Hall com o Digo|MissingReference|NullReference|Missing script|referenced script" | sort | uniq -c | head -20 > "$TOOLS/pedidos_2026-12-12b/t7_sem_digo/log_play1.txt"
echo "log (linhas proibidas/erros): $(wc -l < "$TOOLS/pedidos_2026-12-12b/t7_sem_digo/log_play1.txt")"; cat "$TOOLS/pedidos_2026-12-12b/t7_sem_digo/log_play1.txt"
rs parar_play.cs; tempo
