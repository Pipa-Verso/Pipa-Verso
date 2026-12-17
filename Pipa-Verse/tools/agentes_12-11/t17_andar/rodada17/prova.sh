#!/bin/bash
# t17 rodada17 — Play da cidade aberto, com a trava; não grava nada; NADA a aplicar antes (só provas novas).
#   1. corrida com a pipa (t17_prova_correr17.cs): morador PRONTO até 60 m; senão o jogador vai até o morador que pode correr mais perto
#      (qualquer lugar carregado), espera até 30 s o avatar montar e só então procura o trecho e dispara a fuga → T17_CORRER
#   2. degraus/escada (t17_prova_degraus17.cs): perfil do degrau com colisor × visível ≤ 3 cm; escada COM × SEM t17; no "degrau sem malha
#      visível" diz o que o raio acha em todas as camadas → T17_DEGRAUS, T17_ESCADA_COMPARA
# Fora do Unity (já rodado, só leitura): escadas_malha.py → escadas_malha.txt (as 47 do json × malhas das escadas que se veem).
source "$(dirname "$0")/../rodada15/comum.sh"
P=agentes_12-11/t17_andar/rodada17; mkdir -p $P/correr $P/degraus
RC=$P/correr/prova_correr_resumo.txt; RD=$P/degraus/prova_degraus_resumo.txt
preparar
echo "== 1. corrida com a pipa =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr17.cs 120; esperar_fim "$RC" 40; cat "$RC"
echo "== 2. degraus / escada =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus17.cs 300; esperar_fim "$RD" 360; cat "$RD"
echo "T17_R17: $(grep -o '^T17_CORRER=[A-Z]*' "$RC" | tail -1) | $(grep '^T17_DEGRAUS=' "$RD" | tail -1)"; grep "^T17_ESCADA_COMPARA=" "$RD"
