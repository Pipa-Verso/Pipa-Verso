#!/bin/bash
# Aplica no Assets (SÓ com a trava tools/.trava_unity nossa e fora do Play): refaz as cópias do Assets atual, compila, guarda o
# original em antes/ e copia. Desfazer: bash desfazer.sh
R="D:/Pipa Verse/Pipa-Verse"; L="$R/tools/pedidos_2026-12-08/lista5"; A="$R/PipaVerse-Unity63/Assets/PipaVerse"
grep -q "DESKTOP-NSEI3JI" "$R/tools/.trava_unity/dono.txt" 2>/dev/null || { echo "SEM A TRAVA"; exit 1; }
out=$(bash "$L/preparar.sh" 2>&1); echo "$out" | tail -2; echo "$out" | grep -q "exit 0" || { echo "NÃO COMPILA: nada aplicado"; exit 1; }
for arq in $(cut -d' ' -f1 "$L/mapa.txt" | sort -u); do mkdir -p "$L/antes/$(dirname "$arq")"; [ -f "$L/antes/$arq" ] || cp "$A/$arq" "$L/antes/$arq"; cp "$L/copia/$arq" "$A/$arq"; echo "aplicado $arq"; done
for f in $(cd "$L/novos" && find . -type f -name "*.cs" | sed "s#^./##"); do cp "$L/novos/$f" "$A/$f"; echo "novo $f"; done
