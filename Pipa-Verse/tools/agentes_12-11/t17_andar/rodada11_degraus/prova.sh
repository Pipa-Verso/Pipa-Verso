#!/bin/bash
# t17 rodada11 — PROVA do PesNoChao relativo do andar_jogador em ESCADA / MEIO-FIO-DEGRAU / RAMPA, no Play já aberto com a cidade
# (com a trava). tools/ue/rs/t17_prova_degraus.cs acha os 3 lugares pela cena perto do jogador, anda (tecla D real, relógio 1/60) subindo
# e descendo cada um e mede quadro a quadro: sola de cada pé × MALHA visível do chão (nada dentro > 1 mm; apoio −1…8 mm), deslize no
# apoio ≤ 1 cm, quadril |Δy| ≤ 3 cm/quadro; fotos. Não grava nada, não entra/sai do Play.
# Saída: rodada11_degraus/prova_degraus_resumo.txt (linha T17_DEGRAUS=PASSOU|FALHOU com os números), med_<trecho>.txt, fotos/.
# Ordem sugerida: rodar ANTES do aplicar.sh (estado de hoje) e, se FALHOU, aplicar.sh e rodar de novo (+ a prova do plano da rodada 10).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada11_degraus; R=$P/prova_degraus_resumo.txt
rm -f "$R" $P/med_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova_degraus.cs 240
for k in $(seq 1 60); do grep -q "^FIM\|^ABORTADO" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"; grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU"; exit 3; }
grep "^T17_DEGRAUS=" "$R"
