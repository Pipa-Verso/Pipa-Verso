#!/bin/bash
# OO: uso oo_play2.sh <script.cs em ue/rs> <arg do 2º passo> <espera_s>
T="/d/Pipa Verse/Pipa-Verse/tools"; cd "$T"
st() { bash ue.sh c/estado.cs 30 | tail -1 | grep -o '"result":"[^"]*"'; }
bash rs.sh sem_gravar.cs 30 | tail -1 | grep -o '"result":"[^"]*"'
bash rs.sh play_on.cs 30 | tail -1 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do sleep 6; r=$(st); echo "$r" | grep -q "avatar=True" && break; done; echo "menu: $r"
bash rs.sh fundo_on.cs 30 | tail -1 | grep -o '"result":"[^"]*"'
bash ue.sh c/inicio.cs 30 | tail -1 | grep -o '"result":"[^"]*"'
for i in $(seq 1 20); do sleep 6; r=$(st); echo "$r" | grep -q "avatar=True" && break; done; echo "explorando: $r"
bash rs.sh fundo_on.cs 30 | tail -1 | grep -o '"result":"[^"]*"'
sed "s/@ARG@/ini/" ue/rs/$1 > ue/rs/oo_tmp.cs; bash rs.sh oo_tmp.cs 60 | tail -1 | grep -o '"result":"[^"]*"\|"message":"[^"]*"'
sleep 12
sed "s/@ARG@/$2/" ue/rs/$1 > ue/rs/oo_tmp.cs; bash rs.sh oo_tmp.cs 60 | tail -1 | grep -o '"result":"[^"]*"\|"message":"[^"]*"'
sleep $3
tasklist | grep -i "^Unity.exe" | head -1
bash rs.sh parar_play.cs 30 | tail -1 | grep -o '"result":"[^"]*"'; sleep 8; st
