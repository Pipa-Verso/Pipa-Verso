#!/bin/bash
# percurso_rodar.sh PASTA_EVIDENCIA ROTULO [args do jogo...]  (04/11/2026, plano de otimização)
# Roda Build/Windows/PipaVerse.exe -percurso (o jogo atravessa os 6 bairros sozinho e fecha) e guarda percurso.txt,
# desempenho.txt e Player.log em PASTA_EVIDENCIA/ROTULO_*. Ex.: percurso_rodar.sh evid d3d11_fraco -pc-fraco
DEST="$1"; ROT="$2"; shift 2
EXE="/d/Pipa Verse/PipaVerse-Web/Build/Windows"
mkdir -p "$DEST"; rm -f "$EXE/percurso.txt"
t0=$(date +%s)
( cd "$EXE" && ./PipaVerse.exe -percurso -screen-fullscreen 0 -screen-width 1600 -screen-height 900 "$@" > /dev/null 2>&1 )
echo "$ROT: saiu após $(( $(date +%s) - t0 )) s"
cp "$EXE/percurso.txt" "$DEST/${ROT}_percurso.txt" 2>/dev/null || echo "$ROT: SEM percurso.txt (o jogo fechou antes do fim)"
cp "$EXE/desempenho.txt" "$DEST/${ROT}_desempenho.txt" 2>/dev/null
cp "/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/Player.log" "$DEST/${ROT}_Player.log" 2>/dev/null
