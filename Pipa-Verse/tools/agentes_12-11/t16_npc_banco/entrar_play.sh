#!/bin/bash
# t16: entra no Play sem gravar e carrega a cidade
cd "D:/Pipa Verse/Pipa-Verse/tools"
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; D=agentes_12-11/t16_npc_banco
cp "$S/jogador.json" "$D/jogador.json"; cp "$S/jogador.json.bak" "$D/jogador.json.bak" 2>/dev/null
r() { timeout 90 bash rs.sh $1 60 2>&1 | grep -o '"result":"[^"]*"\|Error:.*' | head -1; }
r so_play.cs; r sem_gravar.cs; r play_on.cs
for i in $(seq 1 40); do x=$(r fundo_on.cs); echo "$x"; [[ "$x" == *runInBackground* ]] && break; sleep 5; done
for i in $(seq 1 10); do x=$(r continuar_sem_gravar.cs); echo "cont $x"; [[ "$x" == *"fora do Play"* || "$x" == *Error* ]] || break; sleep 5; done
r fundo_on.cs
for i in $(seq 1 120); do x=$(r db_entrar_cidade.cs); echo "$(date +%T) $x"; [[ "$x" == *"jogo=True"* ]] && break; sleep 10; done
r db_modo_livre.cs; r fundo_on.cs
