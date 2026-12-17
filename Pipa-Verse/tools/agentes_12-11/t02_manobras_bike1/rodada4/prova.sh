#!/bin/bash
# t02 — prova4 (rodada 4): contato pé×pedal NA MALHA. Play JÁ aberto com a cidade; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
bash rs.sh t02_prova4.cs 60
for i in $(seq 1 30); do [ -f agentes_12-11/t02_manobras_bike1/rodada4/play_prova4_pronto.txt ] && break; sleep 10; done
cat agentes_12-11/t02_manobras_bike1/rodada4/play_prova4_pronto.txt
grep -a "MALHA\|montado\|pedalando\|no ar\|manoplas:" agentes_12-11/t02_manobras_bike1/rodada4/play_prova4.txt | head -12
