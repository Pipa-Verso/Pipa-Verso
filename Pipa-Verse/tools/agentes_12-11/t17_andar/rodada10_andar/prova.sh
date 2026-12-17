#!/bin/bash
# t17 rodada10 — PROVA no Play já aberto com a cidade (com a trava): mesma prova da rodada 9 (t17_prova8.cs, 3 passadas de ANDAR 2,6 m/s:
# normal / sem PesNoChao / sem PesNoChao e sem Contatos; não grava nada, religa tudo) + analisa10.py:
# centro do vaivém (tornozelo × QUADRIL, como o Blender) a ≤ 2 cm de −0,030/−0,033 e deslize ≤ 1 cm em todo apoio na passada NORMAL
# (PesNoChao ligado = o que o jogador vê) e na sem PesNoChao. Saída: rodada10_andar/analise10.txt (+ med8_*.txt copiados).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P8=agentes_12-11/t17_andar/rodada8_andar; P=agentes_12-11/t17_andar/rodada10_andar; R=$P8/prova8_resumo.txt
rm -f "$R" $P8/med8_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova8.cs 90
for k in $(seq 1 40); do grep -q "^FIM\|^ABORTADO" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"; grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU"; exit 3; }
cp $P8/med8_*.txt "$R" $P/
python -I $P/analisa10.py
