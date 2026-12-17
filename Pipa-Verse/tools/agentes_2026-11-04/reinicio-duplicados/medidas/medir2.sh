#!/bin/bash
D="$(cd "$(dirname "$0")" && pwd)"; T="D:/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"
R="$1"; OUT="$D/medida_$R.txt"; : > "$OUT"
cnt() { for i in 1 2 3 4 5 6; do r=$(bash "$T/ue.sh" "$D/contar.cs" 120 | grep -o '"result":"[^"]*"'); [ -n "$r" ] && { echo "$1 $r" >> "$OUT"; return; }; sleep 15; done; echo "$1 FALHOU" >> "$OUT"; }
rel() { for i in 1 2 3 4 5 6; do r=$(bash "$T/ue.sh" "$D/recarregar.cs" 60 | grep -o '"result":"[^"]*"'); [ -n "$r" ] && { echo "recarga $1 $r" >> "$OUT"; break; }; sleep 15; done; sleep 50; }
n0=$(wc -l < "$L")
bash "$T/ciclo.sh" >> "$OUT" 2>&1 || echo CICLO_FALHOU >> "$OUT"
sleep 20; cnt C0
rel 1; cnt C1
rel 2; cnt C2
for i in 1 2 3; do r=$(bash "$T/ue.sh" "$D/hack.cs" 60 | grep -o '"result":"[^"]*"'); [ -n "$r" ] && { echo "$r" >> "$OUT"; break; }; sleep 15; done
rel 3; cnt C3H
rel 4; cnt C4H
tail -n +$n0 "$L" | grep -E "^\[(Povoar|Animais|PovoarArena|Galinhas|Gatos|MUN-08|GTA4/Calçada|Grupos|Chuva\]|Lugares|Trafego\] [0-9]+ ve|CortePorTamanho)" >> "$OUT"
tail -n +$n0 "$L" | grep -E "Exception" | sort | uniq -c | sort -rn | head -8 >> "$OUT"
bash "$T/ue.sh" c/stop.cs 30 > /dev/null
echo FIM >> "$OUT"
