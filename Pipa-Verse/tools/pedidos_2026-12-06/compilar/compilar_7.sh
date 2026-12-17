#!/bin/bash
# 06/12/2026 — depois da compilação completa (compilar_6): apaga os objetos de malha vazia na FONTE (Unity63) e compila de novo
# SEM regerar o mapa (build_rapida.sh). Conferência de furos da cena nova roda junto (só tira malha sem triângulo: não abre furo).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; C="$R/tools/pedidos_2026-12-06/compilar"; V="$R/tools/pedidos_2026-12-06/malhas_vazias"
U="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"
para() { echo "PARADO: $1"; [ -d tools/.trava_unity ] && mv tools/.trava_unity "$C/trava_solta_$(date +%H%M%S)"; echo "$(date +%T) TUDO FIM"; exit 1; }
echo "$(date '+%d/%m %T') === malhas vazias + build rápida ==="
until grep -a -q "TUDO FIM" "$C/compilar_6.log"; do sleep 15; done
grep -a -q "FIM (build limpa OK)" "$C/compilar_6.log" || para "a compilação completa não passou (ver compilar_6.log)"
cp -p "$R/tools/pedidos_2026-12-04/build_perfeita/smoke_player.log" "$C/smoke_completa.log"; cp -p "$R/tools/web/unity_Windows.log" "$C/unity_completa.log"
[ -f tools/.PARAR_MEMORIA ] && para "alerta de memória"
for i in $(seq 1 120); do tasklist | grep -q "^Unity.exe" || break; sleep 5; done
mkdir tools/.trava_unity || para "trava ocupada: $(cat tools/.trava_unity/dono.txt 2>/dev/null)"
echo "malhas vazias 06/12 $(date +%T)" > tools/.trava_unity/dono.txt
cp -p PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity "$V/ReeloCity_antes_vazias.unity"
powershell -NoProfile "Start-Process '$U' -ArgumentList '-projectPath','\"$R/PipaVerse-Unity63\"'"
ok=""; for i in $(seq 1 80); do sleep 15; r=$(timeout 60 bash tools/rs.sh so_play.cs 30 2>&1); echo "$r" | grep -q "compilando=False" && { ok=1; break; }; done
[ -n "$ok" ] || para "editor não ficou pronto"; echo "$r" | grep -q "play=True" && para "editor em Play"
echo medir > "$V/modo.txt"; echo "$(date +%T) $(timeout 900 bash tools/rs.sh vazias_fonte.cs 840 | grep -o '"result":"[^"]*' | head -1)"
echo aplicar > "$V/modo.txt"; echo "$(date +%T) $(timeout 1800 bash tools/rs.sh vazias_fonte.cs 1700 | grep -o '"result":"[^"]*' | head -1)"
head -1 "$V/fonte_aplicar.txt" 2>/dev/null | grep -q "modo aplicar" || para "a limpeza da fonte não gravou relatório"
echo "$(date +%T) fechando editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
for i in $(seq 1 180); do tasklist | grep -q "^Unity.exe" || break; sleep 5; done
tasklist | grep -q "^Unity.exe" && para "o editor não fechou em 15 min"
git checkout -- PipaVerse-Unity63/ProjectSettings 2>/dev/null
mv tools/.trava_unity "$C/trava_solta_$(date +%H%M%S)"; echo "$(date +%T) fonte limpa, trava solta"
( bash tools/web/conferir_furos.sh > "$C/furos_depois_vazias.txt" 2>&1; echo "saída $?" >> "$C/furos_depois_vazias.txt" ) &
bash "$C/build_rapida.sh"; echo "build_rapida saiu com código $?"
wait; echo "conferência de furos da cena nova: $(grep 'furos (cena' "$C/furos_depois_vazias.txt") ($(tail -1 "$C/furos_depois_vazias.txt"))"
echo "$(date +%T) TUDO FIM"
