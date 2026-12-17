#!/bin/bash
# t17 rodada12 — PROVAS no Play já aberto com a cidade (com a trava; não grava nada, não entra/sai do Play):
#  (1) CORRIDA COM A PIPA (tools/ue/rs/t17_prova_correr12.cs, base da rodada 11): um morador foge com a pipa (CorredorPipa do jogo,
#      clipe morador_correr_pipa, PesNoChaoNpc) num trecho reto e plano de 14–18 m: deslize por apoio ≤ 1 cm, centros tornozelo×quadril
#      = Blender (≤ 2 cm; linha BLENDER do gerador_morador_correr_pipa.txt da rodada 12) e pipa × corpo na malha ≥ 0 → T17_CORRER.
#      Corrigido da rodada 11: o chão sob a ponta do pé ignora a pipa da prova (dava "ponta 453 mm abaixo do chão").
#  (2) CONFERÊNCIA RÁPIDA dos clipes regerados (tools/ue/rs/t17_prova_clipes12.cs): pular_correndo (teclas reais), recolher,
#      cadeira_sentar/sentado/levantar, reacao_cambalear/cair/levantar, pegar_chao no jogador: nada do corpo/pés dentro do chão (> 1 mm),
#      apoio −1…8 mm e deslize ≤ 1 cm → T17_CLIPES.
# Saída: prova_correr_resumo.txt, prova_clipes_resumo.txt, med_*.txt, fotos/t17r12_*.png; linha final T17_R12_CLIPES=PASSOU|FALHOU.
# Ordem: aplicar.sh (fora do Play; regera os 8) → Play da cidade → prova.sh
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada12_clipes; RC=$P/prova_correr_resumo.txt; RK=$P/prova_clipes_resumo.txt
grep -q "^T17_GERADOR=OK" $P/gerador_morador_correr_pipa.txt 2>/dev/null || echo "AVISO: morador_correr_pipa ainda NÃO regerado pela rodada 12 (bash $P/aplicar.sh) — a prova da corrida mede o clipe atual"
rm -f "$RC" "$RK" $P/med_correr.txt $P/med_clipe_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
echo "== (1) corrida com a pipa =="
bash rs.sh t17_prova_correr12.cs 90
for k in $(seq 1 30); do grep -q "^FIM" "$RC" 2>/dev/null && break; sleep 5; done
cat "$RC"; grep -q "^FIM" "$RC" || { echo "PROVA DA CORRIDA NÃO TERMINOU"; exit 3; }
C=$(grep -o "^T17_CORRER=[A-Z]*" "$RC" | tail -1)
sleep 2
echo "== (2) clipes regerados =="
bash rs.sh t17_prova_clipes12.cs 120
for k in $(seq 1 60); do grep -q "^FIM" "$RK" 2>/dev/null && break; sleep 5; done
cat "$RK"; grep -q "^FIM" "$RK" || { echo "CONFERÊNCIA DOS CLIPES NÃO TERMINOU"; exit 4; }
K=$(grep -o "^T17_CLIPES=[A-Z]*" "$RK" | tail -1)
echo "$C | $K"
[[ "$C" == "T17_CORRER=PASSOU" && "$K" == "T17_CLIPES=PASSOU" ]] && echo "T17_R12_CLIPES=PASSOU" || echo "T17_R12_CLIPES=FALHOU ($C | $K)"
