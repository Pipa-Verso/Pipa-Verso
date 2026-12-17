#!/bin/bash
# t10 (12/11/2026): UMA sessão de Play (a cidade leva ~12 min para carregar): em cada vista, foto com os materiais de ANTES
# (Lit com as mesmas texturas/ajustes de antes, cópia só na memória) e foto com os NOVOS; custo A/B. uso: bash play_ab.sh
cd "/d/Pipa Verse/Pipa-Verse/tools"
P="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/fotos"; mkdir -p "$P"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B="/d/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/save_play"; mkdir -p "$B"
r(){ timeout 120 bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2; }
troca(){ sed "s#@ARG@#x;$1#" ue/rs/t10_custo_tpl.cs > ue/rs/t10_custo.cs; r t10_custo.cs 60; }
par(){ troca velho; sleep 2; bash t2x.sh "foto $P/antes_$1.png"; sleep 1; troca novo; sleep 2; bash t2x.sh "foto $P/depois_$1.png"; sleep 1; }
for k in $(seq 1 1500); do
  if mkdir .trava_unity 2>/dev/null; then echo "t10 campo grama: Play antes/depois ($(date +%H:%M); a cidade leva ~12 min)" > .trava_unity/dono.txt
    x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"play=False compilando=False"* ]] && { echo PEGUEI $(date +%H:%M:%S); break; }
    rm -f .trava_unity/dono.txt; rmdir .trava_unity; fi; sleep 2; done
cp -p "$S/jogador.json" "$S/jogador.json.bak" "$B/"
r sem_gravar.cs; r play_on.cs
for i in $(seq 1 60); do x=$(timeout 60 bash rs.sh so_play.cs 30 | grep -o 'play=[^"]*'); [[ "$x" == *"play=True compilando=False"* ]] && break; sleep 3; done; echo "$x"
r fundo_on.cs; sleep 4; r db_entrar_cidade.cs 90
for i in $(seq 1 300); do x=$(r db_entrar_cidade.cs 60); [[ "$x" == *"jogo=True"* ]] && break; sleep 4; done; echo "cidade: $x $(date +%H:%M:%S)"
r fundo_on.cs; r db_modo_livre.cs 60; r sol_volta.cs 60
bash t2x.sh limpa; bash t2x.sh "hora 13"; bash t2x.sh "tp 725;0.6;35;0;1"; sleep 15
bash t2x.sh "vista 180;-0.25;3"; sleep 4; par 1_perto_13h
bash t2x.sh "vista 180;-0.35;7"; sleep 3; par 2_media_13h
sed "s#@ARG@#media_13h;ab#" ue/rs/t10_custo_tpl.cs > ue/rs/t10_custo.cs; r t10_custo.cs 60; sleep 45
bash t2x.sh "vista 180;-1.2;16"; sleep 3; par 3_alto_13h
bash t2x.sh "vista 180;-0.9;40"; sleep 4; par 4_alto_longe_13h
bash t2x.sh "hora 16.5"; bash t2x.sh "vista 180;-0.35;7"; sleep 3; par 5_media_16h
bash t2x.sh "hora 13"; bash t2x.sh "tp 712;0.5;-30;0;-1"; sleep 8
bash t2x.sh "vista 0;-0.3;4"; sleep 3; par 6_terra_perto_13h
bash t2x.sh "vista 0;-0.6;14"; sleep 3; par 7_terra_media_13h
bash t2x.sh "estado"
sleep 2; r parar_play.cs
for i in $(seq 1 20); do timeout 60 bash rs.sh so_play.cs 30 | grep -q 'play=False' && break; sleep 3; done
cmp "$S/jogador.json" "$B/jogador.json" && cmp "$S/jogador.json.bak" "$B/jogador.json.bak" && echo SAVE_IGUAL || { cp -p "$B/jogador.json" "$B/jogador.json.bak" "$S/"; cmp "$S/jogador.json" "$B/jogador.json" && echo SAVE_DEVOLVIDO; }
r com_gravar.cs
rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo SOLTEI $(date +%H:%M:%S)
git -C "/d/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings
