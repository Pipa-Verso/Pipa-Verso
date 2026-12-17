#!/bin/bash
# 19/11/2026 (T20): entra no Play da cidade (por setores, Continuar sem gravar, mundo livre) e roda a prova do som do skate:
# "sem" (SomSkate mudo = como era) e "depois". Precisa da trava do Unity (quem chama pega e solta).
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/t20tmp_$1.cs"; rs "t20tmp_$1.cs" "${3:-60}"; }
echo "== $(date +%T)"
if [ "$1" != "semplay" ]; then
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
fi
for rot in ${2:-sem depois}; do
  rs db_modo_livre.cs 40; sleep 3; arg t20_som_skate_prova "$rot" 60; sleep 30
  cat "$R/production/qa/evidence/pedidos_2026-11-19/t20_${rot}_resumo.txt"; echo
done
echo "== fim $(date +%T)"
