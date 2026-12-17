#!/bin/bash
# t17 rodada15 — PLAY 2 (Play NOVO da cidade depois do aplicar.sh, com a trava; não grava nada). Cada prova começa na calçada conhecida.
#   1. sola (t17_prova_sola15.cs)            → andando com IK: −1…8 mm (T17_SOLA=OK) se a correção da sola foi aplicada
#   2. corrida com a pipa (t17_prova_correr12.cs, voo do PesNoChaoNpc) → T17_CORRER (deslize ≤ 1 cm, centros, pipa × corpo)
#   3. clipes no jogador (t17_prova_clipes15.cs, só como estão no jogo) → T17_CLIPES15 (cadeira_*/reacao_* sem IK, pegar_chao, recolher)
#   4. degraus (t17_prova_degraus14.cs) + plano (rodada 10)
# Linha final T17_R15=<sola> | <corrida> | <clipes> | <degraus> | <plano>
source "$(dirname "$0")/comum.sh"
mkdir -p $Q/sola $Q/clipes $Q/degraus
RS=$Q/sola/prova_sola_resumo.txt; RC=agentes_12-11/t17_andar/rodada12_clipes/prova_correr_resumo.txt; RK=$Q/clipes/prova_compara_resumo.txt
RD=agentes_12-11/t17_andar/rodada14_degraus/prova_degraus_resumo.txt
preparar
echo "== 1. sola =="; ir_calcada; rm -f "$RS"; bash rs.sh t17_prova_sola15.cs 120; esperar_fim "$RS" 40; cat "$RS"; S=$(grep -o "^T17_SOLA=[A-Z_]*" "$RS" | tail -1)
echo "== 2. corrida com a pipa =="; ir_calcada; rm -f "$RC"; bash rs.sh t17_prova_correr12.cs 90; esperar_fim "$RC" 30; cat "$RC"; cp "$RC" $Q/prova_correr_resumo.txt 2>/dev/null; C=$(grep -o "^T17_CORRER=[A-Z]*" "$RC" | tail -1)
echo "== 3. clipes =="; ir_calcada; rm -f "$RK"; bash rs.sh t17_prova_clipes15.cs 120; esperar_fim "$RK" 60; cat "$RK"; K=$(grep -o "^T17_CLIPES15=.*" "$RK" | tail -1)
echo "== 4. degraus =="; ir_calcada; rm -f "$RD"; bash rs.sh t17_prova_degraus14.cs 300; esperar_fim "$RD" 300; cat "$RD"; cp "$RD" $Q/degraus/ 2>/dev/null; D=$(grep "^T17_DEGRAUS=" "$RD" | tail -1)
echo "== 5. plano (rodada 10) =="; bash agentes_12-11/t17_andar/rodada10_andar/prova.sh | tail -25 | tee $Q/prova_plano_resumo.txt; PL=$(grep -o "T17_PROVA10=[A-Z]*" $Q/prova_plano_resumo.txt | tail -1)
echo "T17_R15=$S | $C | $K | $D | $PL"
