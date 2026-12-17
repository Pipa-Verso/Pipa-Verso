#!/bin/bash
# entra no Play na cidade em modo livre, sem gravar (t15)
cd "D:/Pipa Verse/Pipa-Verse/tools"
P="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite"
SAVE="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cp "$SAVE/jogador.json" "$P/jogador.json"; cp "$SAVE/jogador.json.bak" "$P/jogador.json.bak" 2>/dev/null
r(){ timeout 120 bash rs.sh "$1" ${2:-60} 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2; }
r sem_gravar.cs; r play_on.cs
for i in $(seq 1 30); do sleep 4; s=$(r so_play.cs 30); [[ "$s" == *"play=True"*"compilando=False"* ]] && break; done; echo "$s"
r fundo_on.cs
for i in $(seq 1 40); do s=$(r db_entrar_cidade.cs 30); echo "$s"; [[ "$s" == *"jogo=True"* ]] && break; sleep 5; done
sleep 8; r fundo_on.cs; r db_modo_livre.cs
