#!/bin/bash
# t17 rodada19 — Play NOVO da cidade depois do aplicar.sh (com a trava; não grava nada). Cada prova começa na calçada conhecida.
#   1. corrida com a pipa (t17_prova_correr19.cs) → T17_CORRER (deslize ≤ 1 cm com o pé travado; pipa × corpo ≥ 0 com a pipa da r18)
#   2. degraus/escada/rampa (t17_prova_degraus19.cs): degrau e rampa também COM × SEM t17 (como a escada) → T17_COMPARA_SEM_T17; os quadros
#      PARADOS (antes de andar / depois de soltar) saem do veredito e vão à parte, com o chão onde o jogador parou (plano ou borda)
source "$(dirname "$0")/../rodada15/comum.sh"
P=agentes_12-11/t17_andar/rodada19; mkdir -p $P/correr $P/degraus
RC=$P/correr/prova_correr_resumo.txt; RD=$P/degraus/prova_degraus_resumo.txt
preparar
echo "== 1. corrida com a pipa =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr19.cs 120; esperar_fim "$RC" 40; cat "$RC"
echo "== 2. degraus / escada / rampa =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus19.cs 300; esperar_fim "$RD" 400; cat "$RD"
echo "T17_R19: $(grep -o '^T17_CORRER=[A-Z]*' "$RC" | tail -1) | $(grep '^T17_DEGRAUS=' "$RD" | tail -1)"; grep "^T17_COMPARA_SEM_T17=\|PARADO" "$RD"
