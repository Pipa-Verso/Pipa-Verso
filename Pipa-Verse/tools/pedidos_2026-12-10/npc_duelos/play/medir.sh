#!/bin/bash
# entra na cidade, põe o jogador na Praça do Vento com a pipa no ar (piloto de teste) e mede 3 min
cd "D:/Pipa Verse/Pipa-Verse"; P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-10/npc_duelos/play"; LOG="$P/${1:-medida}.txt"; : > "$LOG"
r(){ bash tools/rs.sh "$P/nd_$1.cs" 60 2>&1 | grep -o '"result":"[^"]*"\|error CS[^"]*' | cut -c1-600 >> "$LOG"; }
until timeout 60 bash tools/rs.sh so_play.cs 50 2>&1 | grep -q "compilando=False"; do sleep 5; done
timeout 900 bash tools/pedidos_2026-12-07/combate_pipa/play/entrar_tudo.sh >> "$LOG" 2>&1
r prep; sleep 25; r medir; r soltar
for i in $(seq 1 36); do sleep 5; r medir; done
r fora; echo FIM >> "$LOG"
