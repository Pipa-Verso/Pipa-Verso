#!/bin/bash
# t17 rodada16 — PLAY ÚNICO (depois de "bash aplicar.sh preparar"; cidade aberta, com a trava; não grava nada). Cada prova começa na
# calçada conhecida da prova 8 (t17_ir_calcada15.cs, espera o chão até 12 s).
#   1. clipes: NOVO × ANTES de cada um, como no jogo de hoje (t17_prova_clipes16.cs) → T17_ESCOLHA / T17_CLIPES16
#   2. corrida com a pipa (t17_prova_correr16.cs: morador até 60 m com o avatar pronto) → T17_CORRER
#   3. degraus + escada COM × SEM o t17 + perfil do lance (t17_prova_degraus16.cs) → T17_DEGRAUS, T17_ESCADA_COMPARA
# Depois (fora do Play): bash aplicar.sh escolher
source "$(dirname "$0")/../rodada15/comum.sh"
P=agentes_12-11/t17_andar/rodada16; mkdir -p $P/clipes $P/correr $P/degraus
RK=$P/clipes/prova_compara_resumo.txt; RC=$P/correr/prova_correr_resumo.txt; RD=$P/degraus/prova_degraus_resumo.txt
ls ../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/t17_comparar/*_novo.anim >/dev/null 2>&1 || echo "AVISO: sem as cópias (bash $P/aplicar.sh preparar, fora do Play) — a escolha dos clipes vai pular"
preparar
echo "== 1. clipes NOVO × ANTES =="; ir_calcada; rm -f "$RK"; bash rs.sh t17_prova_clipes16.cs 120; esperar_fim "$RK" 80; cat "$RK"
echo "== 2. corrida com a pipa =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr16.cs 120; esperar_fim "$RC" 30; cat "$RC"
echo "== 3. degraus / escada COM × SEM t17 =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus16.cs 300; esperar_fim "$RD" 360; cat "$RD"
echo "T17_R16: $(grep -o '^T17_CLIPES16=.*' "$RK" | tail -1) | $(grep -o '^T17_CORRER=[A-Z]*' "$RC" | tail -1) | $(grep '^T17_DEGRAUS=' "$RD" | tail -1)"
grep "^T17_ESCOLHA=" "$RK"; grep "^T17_ESCADA_COMPARA=" "$RD"
echo "Depois (fora do Play): bash $P/aplicar.sh escolher"
