#!/bin/bash
# 06/12: quando o agente dos postes soltar a trava e o editor fechar: leva o JogoHall.cs corrigido ao Unity63 e tira os 149 .asset
# de malha vazia (só citados por Assets/_Recovery) para malhas_vazias/antes_assets (mv = cópia guardada).
R="D:/Pipa Verse/Pipa-Verse"; F="$R/tools/pedidos_2026-12-06/analise_logs/hall_fix"; V="$R/tools/pedidos_2026-12-06/malhas_vazias"
U="$R/PipaVerse-Unity63"; A="$U/Assets/PipaVerse/Scripts/JogoHall.cs"; cd "$R"
echo "$(date +%T) esperando o agente dos postes soltar a trava"
while [ -d tools/.trava_unity ] || tasklist | grep -qi "^Unity.exe"; do sleep 20; done
mkdir tools/.trava_unity || { echo "trava ocupada"; exit 1; }; echo "hall+assets vazios 06/12 $(date +%T)" > tools/.trava_unity/dono.txt
if cmp -s "$A" "$F/JogoHall_antes.cs"; then cp "$F/JogoHall.cs" "$A"; echo "JogoHall: $(md5sum < "$A") (esperado $(md5sum < "$F/JogoHall.cs"))"; else echo "JogoHall: original mudou desde a cópia, NÃO aplicado"; fi
mkdir -p "$V/antes_assets"; n=0
while read -r p || [ -n "$p" ]; do [ -n "$p" ] || continue; s="$U/$p"; [ -f "$s" ] || { echo "faltou $p"; continue; }
  mv "$s" "$V/antes_assets/" && mv "$s.meta" "$V/antes_assets/" && n=$((n+1)); done < "$V/citados.txt"
echo ".asset de malha vazia tirados: $n de $(awk "NF" "$V/citados.txt" | wc -l) (guardados em malhas_vazias/antes_assets)"
mv tools/.trava_unity "$F/trava_solta_$(date +%H%M%S)"; echo "$(date +%T) FIM, trava solta"
