#!/bin/bash
# t17 rodada22 — Play NOVO da cidade depois do aplicar.sh (com a trava; não grava nada). Cada prova começa na calçada conhecida.
#   1. corrida com a pipa (t17_prova_correr22.cs): 3 moradores (vai até eles se preciso); pipa × CORPO sem os 3 quadros de entrada e sem a
#      pega (≤ 6 cm da ponta presa), que vão à parte → T17_CORRER, T17_PIPA_3, T17_PIPA_GIRO
#   2. degraus (t17_prova_degraus22.cs): degrau COM × SEM a compensação do salto da cápsula (chave T17CompensaSalto, reflexão) e o IK por
#      quadro (chaoE/D, apoioE/D, offQuadril, alvo) no med_*.txt → T17_COMPARA_SEM_T17 (inclui "COM a compensação × SEM")
#   3. plano (rodada 10)
source "$(dirname "$0")/../rodada15/comum.sh"
P=agentes_12-11/t17_andar/rodada22; mkdir -p $P/correr $P/degraus
RC=$P/correr/prova_correr_resumo.txt; RD=$P/degraus/prova_degraus_resumo.txt
preparar
echo "== 1. corrida com a pipa =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr22.cs 120; esperar_fim "$RC" 180; cat "$RC"
echo "== 2. degraus / escada / rampa =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus22.cs 300; esperar_fim "$RD" 480; cat "$RD"
echo "== 3. plano (rodada 10) =="; bash agentes_12-11/t17_andar/rodada10_andar/prova.sh | tail -25 | tee $P/prova_plano_resumo.txt
echo "T17_R22: $(grep -o '^T17_CORRER=[A-Z]*' "$RC" | tail -1) | $(grep -o '^T17_PIPA_GIRO=[A-Z]*' "$RC" | tail -1) | $(grep '^T17_DEGRAUS=' "$RD" | tail -1) | $(grep -o 'T17_PROVA10=[A-Z]*' $P/prova_plano_resumo.txt | tail -1)"
grep "^T17_PIPA_3=\|à parte\|^T17_COMPARA_SEM_T17=" "$RC" "$RD"
