#!/bin/bash
# t02_manobras_bike1 — prova2 (rodada 2). Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
bash rs.sh t02_prova2.cs 60
# ~14 s de jogo com relógio 1/60 (a ~13 fps do editor ≈ 70 s de relógio)
for i in $(seq 1 30); do [ -f agentes_12-11/t02_manobras_bike1/rodada2/play_prova2_pronto.txt ] && break; sleep 10; done
cat agentes_12-11/t02_manobras_bike1/rodada2/play_prova2_pronto.txt
grep -a "manoplas:\|montado\|fala\|montar" agentes_12-11/t02_manobras_bike1/rodada2/play_prova2.txt | head
