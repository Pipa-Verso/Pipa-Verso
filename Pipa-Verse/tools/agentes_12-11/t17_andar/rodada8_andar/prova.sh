#!/bin/bash
# t17 rodada8 — PROVA DA CAUSA (sem aplicar nada). Play JÁ aberto com a cidade; não grava .cs/cena/save; religa tudo no fim.
# 3 passadas de ANDAR 2,6 m/s no mesmo trecho reto: normal / sem PesNoChao / sem PesNoChao e sem ContatosJogadorGenies; grava por
# quadro tornozelos, pontas, quadril, tempo do clipe, estado do PesNoChao e os MÚSCULOS que o avatar do jogador tem (HumanPoseHandler).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada8_andar; R=$P/prova8_resumo.txt; rm -f "$R" $P/med8_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova8.cs 90
for k in $(seq 1 40); do grep -q "^FIM\|^ABORTADO" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"; grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU"; exit 3; }
PYTHONIOENCODING=utf-8 python $P/analisa8.py
