#!/bin/bash
# t17 rodada14 — DEPOIS do aplicar.sh (Play NOVO da cidade, com a trava; não grava nada). Roda, nesta ordem:
#  1. a sola de novo (t17_prova_sola14.cs: andando com IK tem de dar −1…8 mm → T17_SOLA=OK)
#  2. degraus (t17_prova_degraus14.cs: avatar visível na medida, rampa também pela malha da câmera) + o plano (rodada 10)
#  3. a corrida com a pipa (t17_prova_correr12.cs: deslize por apoio ≤ 1 cm com o voo do PesNoChaoNpc)
# Linha final T17_R14=<sola> | <degraus> | <plano> | <corrida>
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada14_sola; PD=agentes_12-11/t17_andar/rodada14_degraus; mkdir -p $PD
RS=$P/prova_sola_resumo.txt; RD=$PD/prova_degraus_resumo.txt; RC=agentes_12-11/t17_andar/rodada12_clipes/prova_correr_resumo.txt
esp() { for k in $(seq 1 $2); do grep -q "^FIM\|^ABORTADO" "$1" 2>/dev/null && break; sleep 10; done; }
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
echo "== 1. sola =="; rm -f "$RS"; bash rs.sh t17_prova_sola14.cs 120; esp "$RS" 20; cat "$RS"; S=$(grep -o "^T17_SOLA=[A-Z_]*" "$RS" | tail -1)
sleep 2
echo "== 2a. corrida com a pipa =="; rm -f "$RC"; bash rs.sh t17_prova_correr12.cs 90; esp "$RC" 10; cat "$RC"; cp "$RC" $P/prova_correr_resumo.txt 2>/dev/null; C=$(grep -o "^T17_CORRER=[A-Z]*" "$RC" | tail -1)
sleep 2
echo "== 2b. degraus =="; rm -f "$RD" $PD/med_*.txt; bash rs.sh t17_prova_degraus14.cs 300; esp "$RD" 150; cat "$RD"; D=$(grep "^T17_DEGRAUS=" "$RD" | tail -1)
echo "== 3. plano (rodada 10) =="; bash agentes_12-11/t17_andar/rodada10_andar/prova.sh | tail -25 | tee $PD/prova_plano_resumo.txt; PL=$(grep -o "T17_PROVA10=[A-Z]*" $PD/prova_plano_resumo.txt | tail -1)
echo "T17_R14=$S | $D | $PL | $C"
