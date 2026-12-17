#!/bin/bash
# t02 — prova6 (rodada 6): prova5 + câmera do jogo de lado, rápido e sprint (W+Shift), 2 fotos por pulo. Rodar DEPOIS do aplicar.sh.
# Play JÁ aberto com a cidade; não entra/sai do Play, não grava .cs, não troca o save. ~25 s de jogo.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
rm -f agentes_12-11/t02_manobras_bike1/rodada6/play_prova6_pronto.txt
bash rs.sh t02_prova6.cs 60
for i in $(seq 1 48); do [ -f agentes_12-11/t02_manobras_bike1/rodada6/play_prova6_pronto.txt ] && break; sleep 10; done
cat agentes_12-11/t02_manobras_bike1/rodada6/play_prova6_pronto.txt
grep -a "montado\|pedalando (amostra\|rápido v\|sprint v\|no ar\|-> Espaço\|!!\|-- pulo\|\[foto" agentes_12-11/t02_manobras_bike1/rodada6/play_prova6.txt | head -60
ls -la agentes_12-11/t02_manobras_bike1/rodada6/fotos/
