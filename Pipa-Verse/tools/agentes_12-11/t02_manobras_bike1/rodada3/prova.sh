#!/bin/bash
# t02_manobras_bike1 — prova3 (rodada 3). Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
bash rs.sh t02_prova3.cs 60
for i in $(seq 1 30); do [ -f agentes_12-11/t02_manobras_bike1/rodada3/play_prova3_pronto.txt ] && break; sleep 10; done
cat agentes_12-11/t02_manobras_bike1/rodada3/play_prova3_pronto.txt
grep -a "montado\|pedalando\|manoplas:\|fala\|montar" agentes_12-11/t02_manobras_bike1/rodada3/play_prova3.txt | head
