#!/bin/bash
# t17 rodada11 — PROVA no Play já aberto com a cidade (com a trava): um morador FOGE com a pipa (CorredorPipa do jogo, clipe
# morador_correr_pipa, PesNoChaoNpc ligado) num trecho reto e plano de 14–18 m; mede deslize de cada apoio (≤ 1 cm), centro do vaivém
# dos tornozelos × quadril contra o Blender (≤ 2 cm; números do gerador_/diag_morador_correr_pipa.txt) e pipa × corpo na malha (≥ 0).
# Não grava nada, não entra/sai do Play. Saída: rodada11_correr_pipa/prova_correr_resumo.txt (linha T17_CORRER=PASSOU|FALHOU),
# med_correr.txt e fotos/t17r11_correr_NN.png. Rodar ANTES do aplicar.sh também vale (mostra o defeito: FALHOU).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada11_correr_pipa; R=$P/prova_correr_resumo.txt
[ -f $P/gerador_morador_correr_pipa.txt ] || [ -f $P/diag_morador_correr_pipa.txt ] || echo "AVISO: sem gerador_/diag_morador_correr_pipa.txt (centros do Blender) — rode bash $P/aplicar.sh [medir] antes"
rm -f "$R" $P/med_correr.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova_correr.cs 90
for k in $(seq 1 30); do grep -q "^FIM" "$R" 2>/dev/null && break; sleep 5; done
cat "$R"; grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU"; exit 3; }
grep "^T17_CORRER=" "$R"
