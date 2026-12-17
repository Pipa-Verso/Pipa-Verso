#!/bin/bash
# 19/11/2026 (T21 lutas): uma rodada de prova no Play (cidade por setores, Continuar sem gravar). Uso: bash rodada.sh <tag> [nome NPC]
# Quem chama pega/solta a trava do Unity. Save do Eduardo: copiado antes e conferido (md5) depois.
TAG="$1"; shift; NOME="$*"
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-19/t21_lutas"
SAVE="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/t21tmp_$1.cs"; rs "t21tmp_$1.cs" "${3:-60}"; }
echo "== $TAG $(date +%T)"
cp "$SAVE" "$W/save/jogador_$(date +%H%M%S).json"; md5sum "$SAVE"
r=$(rs so_play.cs 20); echo "$r"
if ! echo "$r" | grep -q "play=True"; then
  rs sem_gravar.cs 30; rs play_on.cs 30; sleep 25
  for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
  rs fundo_on.cs 30; sleep 3
  for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
  sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 5
fi
[ -n "$INJETAR" ] && arg t21_injetar_chao por 60
arg t21_luta_diag "$TAG $NOME" 60
sleep 52
arg t21_luta_diag "ler" 30
[ -n "$INJETAR" ] && arg t21_injetar_chao tirar 60
echo "== fim $TAG $(date +%T)"; md5sum "$SAVE"
