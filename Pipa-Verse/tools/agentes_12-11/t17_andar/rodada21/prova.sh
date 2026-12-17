#!/bin/bash
# t17 rodada21 — Play da cidade (com a trava; não grava nada). Rodar no PLAY 1 (antes do aplicar.sh: mede e acha o giro da pipa) e no
# PLAY 2 (depois: confere). Cada prova começa na calçada conhecida.
#   1. corrida com a pipa em 3 moradores (t17_prova_correr21.cs): T17_CORRER (1ª corrida: deslize/centros), T17_PIPA_3 (pior folga por
#      morador e a parte do corpo), T17_PIPA_GIRO (+ rodada21/correr/pipa_giro_play.json para o aplicar.sh)
#   2. degraus/escada/rampa COM × SEM t17 (t17_prova_degraus21.cs: agora diz DENTRO DE QUAL MALHA o vértice entrou)
#   3. plano (rodada 10)
source "$(dirname "$0")/../rodada15/comum.sh"
P=agentes_12-11/t17_andar/rodada21; mkdir -p $P/correr $P/degraus
RC=$P/correr/prova_correr_resumo.txt; RD=$P/degraus/prova_degraus_resumo.txt
[ -f $P/antes/PesNoChao.cs ] && echo "(PLAY 2: aplicar.sh já rodou)" || echo "(PLAY 1: antes do aplicar.sh)"
preparar
echo "== 1. corrida com a pipa (3 moradores) =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr21.cs 120; esperar_fim "$RC" 120; cat "$RC"
echo "== 2. degraus / escada / rampa =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus21.cs 300; esperar_fim "$RD" 400; cat "$RD"
echo "== 3. plano (rodada 10) =="; bash agentes_12-11/t17_andar/rodada10_andar/prova.sh | tail -25 | tee $P/prova_plano_resumo.txt
echo "T17_R21: $(grep -o '^T17_CORRER=[A-Z]*' "$RC" | tail -1) | $(grep -o '^T17_PIPA_GIRO=[A-Z]*' "$RC" | tail -1) | $(grep '^T17_DEGRAUS=' "$RD" | tail -1) | $(grep -o 'T17_PROVA10=[A-Z]*' $P/prova_plano_resumo.txt | tail -1)"
grep "^T17_PIPA_3=\|^T17_COMPARA_SEM_T17=" "$RC" "$RD"
