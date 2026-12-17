#!/bin/bash
# t25 (copiado do t22): entra no Play na cidade em modo livre, sem gravar (save copiado antes)
cd "D:/Pipa Verse/Pipa-Verse/tools"
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cp "$S/jogador.json" agentes_12-11/t25_predios/antes/save_jogador.json; cp "$S/jogador.json.bak" agentes_12-11/t25_predios/antes/save_jogador.json.bak 2>/dev/null
q(){ timeout 120 bash rs.sh "$1" ${2:-50} 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "ja em play ou erro: $r"; exit 1; }
q sem_gravar.cs; q play_on.cs
for i in $(seq 1 40); do sleep 3; r=$(bash rs.sh so_play.cs 30 2>&1); [[ "$r" == *"play=True"* ]] && break; done; echo "$r" | grep -o 'play=[A-Za-z]*'
sleep 5; q fundo_on.cs; q continuar_sem_gravar.cs; q fundo_on.cs
q db_entrar_cidade.cs
for i in $(seq 1 40); do sleep 4; r=$(q db_entrar_cidade.cs); [[ "$r" == *"jogo=True"* ]] && break; done; echo "$r"
q fundo_on.cs; q db_modo_livre.cs
