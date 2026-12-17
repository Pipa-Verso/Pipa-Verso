#!/bin/bash
# T7 Play 2: SAVE ANTIGO s1 (cap01/1.2, sem rodaVila, como o do Eduardo) -> Continuar (quarto) -> porta -> cidade; Digo na praça; mapa M.
source "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/prova_comum.sh"
SV="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; TT="$TOOLS/pedidos_2026-12-12b/t7_sem_digo"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L")
cp "$TT/saves_teste/s1_real_cap01_1.2.json" "$SV/jogador.json"; rm -f "$SV/jogador.json.bak"
rs sem_gravar.cs; rs play_on.cs; espera_play || exit 1; T0=$(date +%s); rs fundo_on.cs
sleep 25; rs continuar_sem_gravar.cs; sleep 45; rs t07_digo.cs; foto 10_s1_quarto
rs t07_sair_quarto.cs; sleep 60; rs t07_digo.cs; foto 11_s1_cidade; tempo
(cd "$TOOLS" && bash tel.sh "pos 735;0.4;36"); sleep 12; rs t07_digo.cs
(cd "$TOOLS" && bash tel.sh "pos 735;0.4;36"); sleep 6; rs t07_digo.cs
(cd "$TOOLS" && bash tel.sh "pos 767;0.4;36"); sleep 2; rs t07_digo.cs; foto 12_digo_praca; sleep 4; foto 13_digo_balao; rs t07_digo.cs; tempo
(cd "$TOOLS" && sed "s#@ARG@#0.3 M#" ue/rs/a9_tecla.cs > ue/rs/t07_tecla.cs); rs t07_tecla.cs; sleep 3; foto 14_mapa; (cd "$TOOLS" && sed "s#@ARG@#0.3 M#" ue/rs/a9_tecla.cs > ue/rs/t07_tecla.cs); rs t07_tecla.cs
tail -n +$INI "$L" | grep -a -E "\[Historia\]|\[Prologo\]|cap01|TutorialDigo|DesafioDigo|Hall com o Digo|Exception|Missing script|referenced script" | sort | uniq -c | head -20 > "$TT/log_play2.txt"
tail -n +$INI "$L" | grep -a "\[DigoPraca\]" | head -3 >> "$TT/log_play2.txt"
echo "log:"; cat "$TT/log_play2.txt"
rs parar_play.cs; tempo
