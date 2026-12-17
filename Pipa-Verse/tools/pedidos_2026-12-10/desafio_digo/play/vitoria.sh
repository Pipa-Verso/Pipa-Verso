#!/bin/bash
# teste em Play: entra na cidade, Digo vai à praça, conversa, aceita, solta a pipa e o piloto de teste corta a do Digo
cd "D:/Pipa Verse/Pipa-Verse"; P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-10/desafio_digo/play"; LOG="$P/vitoria.txt"; : > "$LOG"
r(){ bash tools/rs.sh "$P/dd_$1.cs" 60 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-700 >> "$LOG"; }
until timeout 60 bash tools/rs.sh so_play.cs 50 2>&1 | grep -q "compilando=False"; do sleep 5; done
timeout 900 bash tools/pedidos_2026-12-07/combate_pipa/play/entrar_tudo.sh >> "$LOG" 2>&1
r prep; sleep 4; r estado
r perto
for i in $(seq 1 15); do bash tools/rs.sh "$P/dd_estado.cs" 60 2>&1 | grep -o '"result":"[^"]*"' | tee -a "$LOG" | grep -q "escolha=True" && break; sleep 1.5; done
r aceitar; sleep 1; r soltar; sleep 5; r piloto
for i in $(seq 1 40); do sleep 4; bash tools/rs.sh "$P/dd_estado.cs" 60 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-700 | tee -a "$LOG" | grep -q "ult=1 \|ult=-1 \|ult=0 " && break; done
sleep 6; r estado; r pilotofora
echo FIM >> "$LOG"
