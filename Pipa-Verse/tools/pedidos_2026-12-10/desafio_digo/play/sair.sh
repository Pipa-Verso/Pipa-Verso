#!/bin/bash
# 3º relô: aceita, solta a pipa, amostra as juntas do Digo (40 quadros) e depois sai da praça (derrota por sair)
cd "D:/Pipa Verse/Pipa-Verse"; P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-10/desafio_digo/play"; LOG="$P/sair.txt"; : > "$LOG"
r(){ bash tools/rs.sh "$P/dd_$1.cs" 60 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-700 >> "$LOG"; }
until timeout 60 bash tools/rs.sh so_play.cs 50 2>&1 | grep -q "compilando=False"; do sleep 5; done
timeout 900 bash tools/pedidos_2026-12-07/combate_pipa/play/entrar_tudo.sh >> "$LOG" 2>&1
r prep; sleep 4; r estado; r perto
for i in $(seq 1 15); do bash tools/rs.sh "$P/dd_estado.cs" 60 2>&1 | grep -o '"result":"[^"]*"' | tee -a "$LOG" | grep -q "escolha=True" && break; sleep 1.5; done
r aceitar; sleep 1; r soltar
for i in $(seq 1 40); do r juntas; sleep 0.7; done
r estado; r longe
for i in $(seq 1 10); do sleep 3; bash tools/rs.sh "$P/dd_estado.cs" 60 2>&1 | grep -o '"result":"[^"]*"' | cut -c1-700 | tee -a "$LOG" | grep -q "motivo=Você saiu" && break; done
sleep 8; r perto
for i in $(seq 1 15); do bash tools/rs.sh "$P/dd_estado.cs" 60 2>&1 | grep -o '"result":"[^"]*"' | tee -a "$LOG" | grep -q "escolha=True" && break; sleep 1.5; done
r recusar; sleep 2; r estado
echo FIM >> "$LOG"
