#!/bin/bash
# T7 Play 5: o balão do Digo (saudação + fala solta) visível e o texto dele; cartão do mouse fora da frente só para a foto.
source "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/prova_comum.sh"
TT="$TOOLS/pedidos_2026-12-12b/t7_sem_digo"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L")
bal() { (cd "$TOOLS" && sed "s#@ARG@#$1#" ue/rs/t07_balao.cs > ue/rs/t07_balao_tmp.cs); rs t07_balao_tmp.cs; }
rs sem_gravar.cs; rs play_on.cs; espera_play || exit 1; T0=$(date +%s); rs fundo_on.cs
sleep 25; rs t07_comecar.cs; sleep 30; rs t07_criar.cs 60; sleep 10
(cd "$TOOLS" && bash tel.sh "pos 735;0.4;36"); sleep 10; rs t07_digo.cs
bal esconder; rs t07_frente_digo.cs; sleep 1; bal esconder; foto 40_digo_saudacao_balao; bal esconder; sleep 1; bal esconder; foto 41_digo_balao; sleep 1; bal esconder; foto 42_digo_fala_solta; bal esconder; rs t07_falando.cs
tail -n +$INI "$L" | grep -a -E "\[DigoPraca\]|\[VozDigo\]|\[Historia\]|\[Prologo\]|TutorialDigo|DesafioDigo|NullReference|Missing script" | sort | uniq -c > "$TT/log_play5.txt"; echo "log:"; cat "$TT/log_play5.txt"
rs parar_play.cs; tempo
