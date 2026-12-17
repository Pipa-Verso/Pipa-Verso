#!/bin/bash
# t10 (12/11/2026): aplica texturas + shaders + materiais (só assets, nenhuma cena). Com trava do Unity; editor fora do Play.
cd "/d/Pipa Verse/Pipa-Verse/tools"; T="/d/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama"; U="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
FILA="agentes_12-11/fila_trava.txt"; grep -qx t10 "$FILA" || echo t10 >> "$FILA"
while true; do
  if [ "$(head -1 "$FILA" | tr -d ' ')" = "t10" ] && mkdir .trava_unity 2>/dev/null; then
    sed -i '1d' "$FILA"; echo "t10 campo grama: aplicar texturas/shader + Play ($(date +%H:%M); cidade ~12 min)" > .trava_unity/dono.txt
    for j in $(seq 1 60); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"play=False compilando=False"* ]] && break; sleep 5; done
    echo PEGUEI $(date +%H:%M:%S) "$x"; break; fi
  sleep 3; done
mkdir -p agentes_12-11/travas; until mkdir agentes_12-11/travas/GramaLamina.shader 2>/dev/null; do sleep 10; done
r=$(timeout 80 bash rs.sh so_play.cs 50); if [[ "$r" == *"play=False"* ]]; then
  mkdir -p "$U/Cenario/ReeloCity/Texturas/ChaoNatural"; cp "$T"/texturas/ChaoN_* "$U/Cenario/ReeloCity/Texturas/ChaoNatural/"
  cp "$T/shader/ChaoNatural.shader" "$T/shader/ChaoNatural.hlsl" "$T/shader/ChaoNaturalParams.hlsl" "$U/Shaders/"
  python "$T/patch_lamina.py"
fi
timeout 200 bash rs.sh refresh.cs 180 2>&1 | grep -o '"result":"[^"]*"' ; 
sed "s#@ARG@#aplicar#" ue/rs/t10_aplicar.cs > ue/rs/t10_aplicar_tmp.cs; A=$(timeout 400 bash rs.sh t10_aplicar_tmp.cs 380 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -5); echo "$A"
rmdir agentes_12-11/travas/GramaLamina.shader
grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"
if [[ "$A" != *"ChaoNatural terra=PipaVerse/ChaoNatural"* ]]; then echo "APLICAR FALHOU - não entro no Play"; rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo SOLTEI $(date +%H:%M:%S); exit 1; fi
echo "--- Play ---"
echo "t10 campo grama: Play antes/depois ($(date +%H:%M); a cidade leva ~12 min)" > .trava_unity/dono.txt
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B="/d/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/save_play"; mkdir -p "$B"; P="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/fotos"; mkdir -p "$P"
r(){ timeout 120 bash rs.sh "$1" "${2:-60}" 2>&1 | grep -oE '"(result|error)":"[^"]*"' | head -2; }
troca(){ sed "s#@ARG@#x;$1#" ue/rs/t10_custo_tpl.cs > ue/rs/t10_custo.cs; r t10_custo.cs 60; }
par(){ troca velho; sleep 2; bash t2x.sh "foto $P/antes_$1.png"; sleep 1; troca novo; sleep 2; bash t2x.sh "foto $P/depois_$1.png"; sleep 1; }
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
