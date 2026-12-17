#!/bin/bash
# t17 rodada15 — PLAY 1 (cidade aberta, com a trava; não grava nada). ANTES do aplicar.sh. Primeira coisa do Play (sem escada antes).
#   1. diagnóstico da sola (t17_prova_sola15.cs) na calçada conhecida → rodada15/sola/prova_sola_resumo.txt: T17_SOLA e TORNOZELO_APOIO_CLIPE
#      (o aplicar.sh lê isto para decidir a correção da sola)
source "$(dirname "$0")/comum.sh"
mkdir -p $Q/sola $Q/clipes; R=$Q/sola/prova_sola_resumo.txt; rm -f "$R"
preparar; ir_calcada
bash rs.sh t17_prova_sola15.cs 120
esperar_fim "$R" 40 || echo "DIAGNÓSTICO NÃO TERMINOU"
cat "$R"
echo "PLAY1: $(grep -o '^T17_SOLA=[A-Z_]*' "$R" | tail -1) $(grep -o '^TORNOZELO_APOIO_CLIPE=[0-9.]*' "$R")"
echo "Próximo (fora do Play): bash $Q/aplicar.sh"
