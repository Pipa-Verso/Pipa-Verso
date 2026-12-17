#!/bin/bash
# t17 rodada13 — PROVA dos degraus (tools/ue/rs/t17_prova_degraus13.cs; o PesNoChao é o da rodada 12, já aplicado — NADA a aplicar)
# + a do plano (rodada10). Play da cidade aberto, com a trava. Mudou só a PROCURA (ver cabeçalho do .cs): degrau em até 3000 pontos com
# o motivo de cada recusa, escada com chão 1,0/0,8 m e tolerância 20 cm nas 47, rampa também pelas coordenadas do rampas_criar.cs.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada13_degraus; R=$P/prova_degraus_resumo.txt
python -I agentes_12-11/t17_andar/rodada12_degraus/aplicar_pes.py testar | grep -q JA_APLICADO || echo "AVISO: PesNoChao sem a rodada 12"
rm -f "$R" $P/med_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova_degraus13.cs 300
for k in $(seq 1 150); do grep -q "^FIM\|^ABORTADO" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"; grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU"; exit 3; }
D=$(grep "^T17_DEGRAUS=" "$R" | tail -1); echo "$D"
bash agentes_12-11/t17_andar/rodada10_andar/prova.sh | tail -25 | tee $P/prova_plano_resumo.txt
PL=$(grep -o "T17_PROVA10=[A-Z]*" $P/prova_plano_resumo.txt | tail -1)
if [[ "$D" == T17_DEGRAUS=PASSOU* && "$PL" == "T17_PROVA10=PASSOU" ]]; then echo "T17_R13_DEGRAUS=PASSOU"; else echo "T17_R13_DEGRAUS=FALHOU ($D | $PL)"; fi
