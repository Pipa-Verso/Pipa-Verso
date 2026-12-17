#!/bin/bash
# uso: play_fotos.sh antes|depois   (com a trava tools/.trava_unity já pega)
T="/d/Pipa Verse/Pipa-Verse/tools"; B="$T/agentes_2026-11-05/BB_braco"; S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
mkdir -p "$B/save_$1"; cp -p "$S/jogador.json" "$B/save_$1/" ; cp -p "$S/jogador.json.bak" "$B/save_$1/" 2>/dev/null
cd "$T"; bash rs.sh play_on.cs 30 | tail -1
ok=0; for i in $(seq 1 30); do sleep 6; r=$(bash ue.sh c/estado.cs 30 | tail -1 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "avatar=True" && { ok=1; break; }; done
echo "menu: $r"; bash ue.sh c/inicio.cs 30 | tail -1
for i in $(seq 1 20); do sleep 6; r=$(bash ue.sh c/estado.cs 30 | tail -1 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "avatar=True" && break; done
echo "explorando: $r"; echo "$r" | grep -q "avatar=True" || { bash rs.sh parar_play.cs 30 | tail -1; echo FALHOU_PLAY; }
sed "s/@ARG@/ini/" ue/rs/bb_braco_foto.cs > ue/rs/bb_tmp.cs; bash rs.sh bb_tmp.cs 60 | tail -1
sleep 12
sed "s/@ARG@/$1/" ue/rs/bb_braco_foto.cs > ue/rs/bb_tmp.cs; bash rs.sh bb_tmp.cs 60 | tail -1
sleep 12
bash rs.sh parar_play.cs 30 | tail -1; sleep 6; bash ue.sh c/estado.cs 15 | tail -1 | grep -o '"result":"[^"]*"'
cp -p "$B/save_$1/jogador.json" "$S/jogador.json"; [ -f "$B/save_$1/jogador.json.bak" ] && cp -p "$B/save_$1/jogador.json.bak" "$S/jogador.json.bak"
cmp "$B/save_$1/jogador.json" "$S/jogador.json" && echo SAVE_OK
cmp "$B/save_$1/jogador.json.bak" "$S/jogador.json.bak" && echo SAVE_BAK_OK
cd "/d/Pipa Verse/Pipa-Verse"; git status --short PipaVerse-Unity63/ProjectSettings
ls "/d/Pipa Verse/Pipa-Verse/production/qa/evidence/braco-foto-2026-11-05/" | grep "^$1"
