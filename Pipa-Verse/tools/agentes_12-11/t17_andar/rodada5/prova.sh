#!/bin/bash
# t17_andar — PROVA 5 (rodada 5, 13/11): prova VISUAL do deslize do pé ("t17 você não me mostrou").
# Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs/cena, não troca o save, sem câmera temporária.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada5; R=$P/prova5_resumo.txt; rm -f "$R"
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
[[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo continua aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova5.cs 90
for k in $(seq 1 30); do grep -q "^FIM\|^ABORTADO" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"
grep -q "^FIM" "$R" || { echo "PROVA NÃO TERMINOU (sem linha FIM) — ver $R"; exit 3; }
grep -q "^ABORTADO" "$R" && exit 4
echo "== fotos: $(ls $P/fotos/t17p5_andar_*.png 2>/dev/null | wc -l) do andar, $(ls $P/fotos/t17p5_correr_*.png 2>/dev/null | wc -l) do correr"
echo "== montagem (fora do Unity)"
PYTHONIOENCODING=utf-8 python $P/monta.py
ls -la $P/t17_andar_pe.gif $P/t17_correr_pe.gif $P/t17_andar_apoio.png $P/t17_correr_apoio.png $P/t17_comparacao.png 2>&1
