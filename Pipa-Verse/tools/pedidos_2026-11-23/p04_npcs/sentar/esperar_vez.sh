#!/bin/bash
# 26/11/2026 (P04 SENTAR): espera a VEZ na fila oficial da trava (tools/agentes_12-11/fila_trava.txt) conferindo a cada 20 s, e então roda a vaga.
# A vez é: a primeira linha da fila começa por SENTAR e tools/.trava_unity não existe. Aí tira a linha SENTAR da fila e chama
# vaga_clipes.sh <tag> aplicar (que pega a trava, compila a seco antes, confere a memória, roda UM Play, fecha e solta).
# Uso: bash sentar/esperar_vez.sh <tag> [minutos máximos, padrão 120]
set -u
TAG="${1:?tag}"; MAXMIN="${2:-120}"
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; F="$T/agentes_12-11/fila_trava.txt"; cd "$W"
log() { echo "$(date +%H:%M:%S) [sentar vez $TAG] $*" | tee -a "$W/medidas/sentar.log"; }
n=$(( MAXMIN * 3 ))
for i in $(seq 1 "$n"); do
  [ -e "$T/.PARAR_MEMORIA" ] && { log "existe .PARAR_MEMORIA — paro de esperar"; exit 4; }
  primeira=$(grep -v '^[[:space:]]*$' "$F" 2>/dev/null | head -1)
  if [ ! -d "$T/.trava_unity" ] && { [ -z "$primeira" ] || [ "${primeira:0:6}" = "SENTAR" ]; }; then
    sed -i '/^SENTAR/d' "$F"; log "é a vez do SENTAR (esperei $(( (i-1)*20 )) s): rodo a vaga"
    exec bash sentar/vaga_clipes.sh "$TAG" aplicar
  fi
  sleep 20
done
log "esperei $MAXMIN min e a vez não chegou (trava: $(cat "$T/.trava_unity/dono.txt" 2>/dev/null); primeira da fila: ${primeira:0:40})"; exit 5
