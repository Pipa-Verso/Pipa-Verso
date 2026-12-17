#!/bin/bash
# T7 — passo 2: cópia das 3 cenas em antes/Cenas, roda t07_cenas.cs (apaga os objetos de capítulo e grava), confere.
set -u
TOOLS="D:/Pipa Verse/Pipa-Verse/tools"; PV="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"; T="$TOOLS/pedidos_2026-12-12b/t7_sem_digo"
grep -q "^t7" "$TOOLS/.trava_unity/dono.txt" 2>/dev/null || { echo "SEM TRAVA"; exit 1; }
C=("Cenas/ReeloCity.unity" "Gerado/Cidade/Setores/Perto_-1_1.unity" "Gerado/Cidade/Setores/Perto_-1_-1.unity")
mkdir -p "$T/antes/Cenas"; for c in "${C[@]}"; do cp -p "$PV/$c" "$T/antes/Cenas/$(basename "$c")"; done
r=$(cd "$TOOLS" && bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "EM PLAY: $r"; exit 1; }
cd "$TOOLS" && bash rs.sh t07_cenas.cs 280 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | tee "$T/cenas_resultado.txt"
for c in "${C[@]}"; do echo "$(basename "$c"): Cap1/Cap2=$(grep -c 'm_Name: Cap[12]_' "$PV/$c") Folhas_Secas=$(grep -c 'm_Name: Folhas_Secas' "$PV/$c") u115=$(grep -c '^--- !u!115' "$PV/$c")"; done | tee -a "$T/cenas_resultado.txt"
