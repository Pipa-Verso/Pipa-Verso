#!/bin/bash
# t11 rodada 3 (13/11): Play já aberto com a cidade. Mede as pipas dos empinadores a <= 35 m do jogador (sem limite de distância da pipa).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala do Digo continua aberta"; exit 1; fi
sleep 45   # molecada no ar
bash rs.sh t11_prova3.cs 60
sleep 100
cat "agentes_12-11/t11_pipas_tremendo/prova3.txt"
# Esperado: ANTES e DEPOIS com >= 3 pipas medidas; DEPOIS com cabeça para baixo ~0 % (ANTES ~45 %) e tranco do giro p95 bem menor;
# linha/altura médias parecidas nas duas fases. Fotos: agentes_12-11/t11_pipas_tremendo/fotos/t11_r3_*.png
