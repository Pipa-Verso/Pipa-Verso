#!/bin/bash
# t17 rodada18 — Play NOVO da cidade depois do aplicar.sh (com a trava; não grava nada). Cada prova começa na calçada conhecida.
#   1. corrida com a pipa (t17_prova_correr18.cs; centros do Blender lidos de rodada12_clipes/gerador_morador_correr_pipa.txt) → T17_CORRER
#      (deslize ≤ 1 cm por apoio, centros ≤ 2 cm do Blender, pipa × corpo ≥ 0)
#   2. degraus/escada/rampa (t17_prova_degraus18.cs: colisor separado do visual "_colisor"/ColisorSetor conta como a malha que se vê;
#      3 exemplos de perfil recusado) → T17_DEGRAUS, T17_ESCADA_COMPARA
source "$(dirname "$0")/../rodada15/comum.sh"
P=agentes_12-11/t17_andar/rodada18; mkdir -p $P/correr $P/degraus
RC=$P/correr/prova_correr_resumo.txt; RD=$P/degraus/prova_degraus_resumo.txt
preparar
echo "== 1. corrida com a pipa =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr18.cs 120; esperar_fim "$RC" 40; cat "$RC"
echo "== 2. degraus / escada =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus18.cs 300; esperar_fim "$RD" 360; cat "$RD"
echo "T17_R18: $(grep -o '^T17_CORRER=[A-Z]*' "$RC" | tail -1) | $(grep '^T17_DEGRAUS=' "$RD" | tail -1)"; grep "^T17_ESCADA_COMPARA=\|perfil recusado" "$RD"
