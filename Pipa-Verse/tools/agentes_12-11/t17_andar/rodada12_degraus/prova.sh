#!/bin/bash
# t17 rodada12 — PROVA do PesNoChao relativo do andar_jogador em ESCADA / MEIO-FIO / RAMPA + a prova do PLANO (rodada 10), no Play já
# aberto com a cidade (com a trava). tools/ue/rs/t17_prova_degraus12.cs: acha o meio-fio rua→calçada (colisor = malha visível), a escada
# (todas as 47; leva o jogador até a mais perto que carregar) e a rampa (perto ou pelas rampas da cena), anda com a tecla D real
# (relógio 1/60) subindo e descendo e mede quadro a quadro a MALHA dos pés × MALHA visível do chão (nada dentro > 1 mm; apoio −1…8 mm;
# deslize ≤ 1 cm; quadril |Δy| ≤ 3 cm/quadro); fotos; no fim devolve o jogador ao começo. Depois roda rodada10_andar/prova.sh (plano:
# centros × Blender e deslize; tem de continuar T17_PROVA10=PASSOU). Não grava nada, não entra/sai do Play.
# Saída: rodada12_degraus/prova_degraus_resumo.txt (T17_DEGRAUS=PASSOU|FALHOU), med_<trecho>.txt, fotos/t17r12_*.png; linha final
# T17_R12_DEGRAUS=PASSOU só se as duas passarem.   Ordem: aplicar.sh (fora do Play) → Play da cidade → prova.sh
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada12_degraus; R=$P/prova_degraus_resumo.txt
python -I $P/aplicar_pes.py testar | grep -q JA_APLICADO || echo "AVISO: o PesNoChao.cs ainda NÃO tem a rodada 12 (rode bash $P/aplicar.sh fora do Play) — a prova mede o estado atual"
rm -f "$R" $P/med_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova_degraus12.cs 240
for k in $(seq 1 120); do grep -q "^FIM\|^ABORTADO" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"; grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU"; exit 3; }
D=$(grep "^T17_DEGRAUS=" "$R" | tail -1); echo "$D"
echo "== prova do plano (rodada 10) =="
bash agentes_12-11/t17_andar/rodada10_andar/prova.sh | tail -25 | tee $P/prova_plano_resumo.txt
PL=$(grep -o "T17_PROVA10=[A-Z]*" $P/prova_plano_resumo.txt | tail -1); echo "$PL"
[[ "$D" == T17_DEGRAUS=PASSOU* && "$PL" == "T17_PROVA10=PASSOU" ]] && echo "T17_R12_DEGRAUS=PASSOU" || echo "T17_R12_DEGRAUS=FALHOU ($D | $PL)"
