#!/bin/bash
# t17 rodada9 — PROVA no Play (já aberto, cidade carregada, com a trava): a mesma prova 8 (t17_prova8.cs: 3 passadas de ANDAR 2,6 m/s —
# normal / sem PesNoChao / sem PesNoChao e sem ContatosJogadorGenies; não grava nada, religa tudo) + analisa9.py com o critério:
# centro do vaivém de cada pé a ≤ 2 cm do Blender (−0,030 / −0,033) e deslize ≤ 1 cm em todo apoio, na passada NORMAL (o que o
# jogador vê) e na do clipe puro. Saída: rodada9_andar/analise9.txt (+ med8_*.txt copiados para rodada9_andar/).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P8=agentes_12-11/t17_andar/rodada8_andar; P9=agentes_12-11/t17_andar/rodada9_andar; R=$P8/prova8_resumo.txt
rm -f "$R" $P8/med8_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova8.cs 90
for k in $(seq 1 40); do grep -q "^FIM\|^ABORTADO" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"; grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU"; exit 3; }
cp $P8/med8_*.txt "$R" $P9/
python -I $P9/analisa9.py
