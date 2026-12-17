#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
estado() { bash rs.sh so_play.cs 50 2>&1 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
for i in $(seq 1 360); do r=$(estado); echo "$(date +%T) $r"; [[ "$r" == "play=False compilando=False" ]] && break; sleep 30; done
r=$(estado); [[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA $r"; exit 1; }
bash rs.sh t1_criar_config.cs 60 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'
for i in $(seq 1 20); do r=$(estado); [[ "$r" == "play=False compilando=False" ]] && break; sleep 3; done
[[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA foto $r"; exit 1; }
bash rs.sh t1_foto_instrucao.cs 120 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"diagnostics":\[[^]]*\]'
echo FIM
