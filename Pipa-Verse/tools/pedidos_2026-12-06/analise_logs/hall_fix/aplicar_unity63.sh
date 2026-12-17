#!/bin/bash
# 06/12: leva o JogoHall.cs corrigido ao Unity63 quando o editor da limpeza fechar (trava + md5).
R="D:/Pipa Verse/Pipa-Verse"; F="$R/tools/pedidos_2026-12-06/analise_logs/hall_fix"; A="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoHall.cs"
cd "$R"
until grep -a -q "fonte limpa, trava solta\|PARADO\|TUDO FIM" tools/pedidos_2026-12-06/compilar/compilar_7.log; do sleep 15; done
while tasklist | grep -qi "^Unity.exe"; do sleep 15; done
until mkdir tools/.trava_unity 2>/dev/null; do sleep 15; done
echo "hall_fix 06/12 $(date +%T)" > tools/.trava_unity/dono.txt
cmp -s "$A" "$F/JogoHall_antes.cs" || { echo "$(date +%T) original mudou desde a cópia: NÃO aplicado"; mv tools/.trava_unity "$F/trava_solta_$(date +%H%M%S)"; exit 1; }
cp "$F/JogoHall.cs" "$A"; md5sum "$A" "$F/JogoHall.cs"
mv tools/.trava_unity "$F/trava_solta_$(date +%H%M%S)"; echo "$(date +%T) JogoHall aplicado no Unity63, trava solta"
