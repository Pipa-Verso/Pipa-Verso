#!/bin/bash
# t17 rodada20 — Play NOVO da cidade depois do aplicar.sh (com a trava; não grava nada). Cada prova começa na calçada conhecida.
#   1. corrida com a pipa (t17_prova_correr20.cs) → T17_CORRER (todo apoio ≤ 1 cm; pipa × corpo ≥ 0)
#   2. degraus/escada/rampa COM × SEM t17 (t17_prova_degraus20.cs) → T17_DEGRAUS (andando), T17_COMPARA_SEM_T17
#   3. plano (rodada 10) → T17_PROVA10 (tem de continuar PASSOU com o balanço novo)
source "$(dirname "$0")/../rodada15/comum.sh"
P=agentes_12-11/t17_andar/rodada20; mkdir -p $P/correr $P/degraus
RC=$P/correr/prova_correr_resumo.txt; RD=$P/degraus/prova_degraus_resumo.txt
preparar
echo "== 1. corrida com a pipa =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr20.cs 120; esperar_fim "$RC" 40; cat "$RC"
echo "== 2. degraus / escada / rampa =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus20.cs 300; esperar_fim "$RD" 400; cat "$RD"
echo "== 3. plano (rodada 10) =="; bash agentes_12-11/t17_andar/rodada10_andar/prova.sh | tail -25 | tee $P/prova_plano_resumo.txt
echo "T17_R20: $(grep -o '^T17_CORRER=[A-Z]*' "$RC" | tail -1) | $(grep '^T17_DEGRAUS=' "$RD" | tail -1) | $(grep -o 'T17_PROVA10=[A-Z]*' $P/prova_plano_resumo.txt | tail -1)"
grep "^T17_COMPARA_SEM_T17=\|PARADO" "$RD"
