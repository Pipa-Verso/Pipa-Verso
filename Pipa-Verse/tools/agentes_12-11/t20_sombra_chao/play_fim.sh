#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
q(){ timeout 120 bash rs.sh "$1" ${2:-50} 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2; }
q parar_play.cs; for i in $(seq 1 30); do sleep 3; r=$(bash rs.sh so_play.cs 30 2>&1); [[ "$r" == *"play=False"* ]] && break; done
cp agentes_12-11/t20_sombra_chao/antes/save_jogador.json "$S/jogador.json"; [ -f agentes_12-11/t20_sombra_chao/antes/save_jogador.json.bak ] && cp agentes_12-11/t20_sombra_chao/antes/save_jogador.json.bak "$S/jogador.json.bak"
cmp agentes_12-11/t20_sombra_chao/antes/save_jogador.json "$S/jogador.json" && echo SAVE_IGUAL
q com_gravar.cs
git -C "D:/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings
