#!/bin/bash
# t10 (12/11/2026): fotos no Play (câmera do jogo) do campão da Praça do Vento + custo. uso: bash play_fotos.sh antes|depois [ab]
cd "/d/Pipa Verse/Pipa-Verse/tools"
F=$1; AB=$2; P="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/fotos"; mkdir -p "$P"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B="/d/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/save_$F"; mkdir -p "$B"
r(){ timeout 120 bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2; }
for k in $(seq 1 1500); do
  if mkdir .trava_unity 2>/dev/null; then echo "t10 campo grama: fotos $F no Play ($(date +%H:%M))" > .trava_unity/dono.txt
    x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"play=False compilando=False"* ]] && { echo PEGUEI $(date +%H:%M:%S); break; }
    echo "editor ocupado ($x)"; rm -f .trava_unity/dono.txt; rmdir .trava_unity; fi
  sleep 6; done
cp -p "$S/jogador.json" "$S/jogador.json.bak" "$B/"
r sem_gravar.cs; r play_on.cs
for i in $(seq 1 30); do x=$(timeout 60 bash rs.sh so_play.cs 30 | grep -o 'play=[^"]*'); [[ "$x" == *"play=True compilando=False"* ]] && break; sleep 3; done; echo "$x"
r fundo_on.cs; sleep 4; r db_entrar_cidade.cs 90
for i in $(seq 1 40); do x=$(r db_entrar_cidade.cs 60); [[ "$x" == *"jogo=True"* ]] && break; sleep 3; done; echo "cidade: $x"
r fundo_on.cs; r db_modo_livre.cs 60; r sol_volta.cs 60
bash t2x.sh limpa; bash t2x.sh "hora 13"; bash t2x.sh "tp 725;0.6;35;0;1"; sleep 8
bash t2x.sh "vista 180;-0.25;3"; sleep 3; bash t2x.sh "foto $P/${F}_1_perto_13h.png"
bash t2x.sh "vista 180;-0.35;7"; sleep 3; bash t2x.sh "foto $P/${F}_2_media_13h.png"
sed "s#@ARG@#${F}_media;${AB:-simples}#" ue/rs/t10_custo_tpl.cs > ue/rs/t10_custo.cs; r t10_custo.cs 60; sleep 25
bash t2x.sh "vista 180;-1.2;16"; sleep 3; bash t2x.sh "foto $P/${F}_3_alto_13h.png"
bash t2x.sh "vista 180;-0.9;40"; sleep 3; bash t2x.sh "foto $P/${F}_4_alto_longe_13h.png"
bash t2x.sh "hora 16.5"; bash t2x.sh "vista 180;-0.35;7"; sleep 3; bash t2x.sh "foto $P/${F}_5_media_16h.png"
bash t2x.sh "hora 13"; bash t2x.sh "tp 712;0.5;-30;0;-1"; sleep 6
bash t2x.sh "vista 0;-0.3;4"; sleep 3; bash t2x.sh "foto $P/${F}_6_terra_perto_13h.png"
bash t2x.sh "vista 0;-0.6;14"; sleep 3; bash t2x.sh "foto $P/${F}_7_terra_media_13h.png"
bash t2x.sh "estado"
sleep 2; r parar_play.cs
for i in $(seq 1 20); do timeout 60 bash rs.sh so_play.cs 30 | grep -q 'play=False' && break; sleep 3; done
cmp "$S/jogador.json" "$B/jogador.json" && cmp "$S/jogador.json.bak" "$B/jogador.json.bak" && echo SAVE_IGUAL || { cp -p "$B/jogador.json" "$B/jogador.json.bak" "$S/"; cmp "$S/jogador.json" "$B/jogador.json" && echo SAVE_DEVOLVIDO; }
r com_gravar.cs
rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo SOLTEI $(date +%H:%M:%S)
git -C "/d/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings
