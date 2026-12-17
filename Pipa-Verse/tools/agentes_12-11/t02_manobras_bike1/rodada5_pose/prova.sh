#!/bin/bash
# (cópia da rodada5/prova.sh do t02 — mede pé×pedal NA MALHA no Play, pedalando e no ar nos 2 pulos; rodar DEPOIS do aplicar.sh, num Play novo)
# ATENÇÃO: a 4,5 m/s o Pedalar usa a pose SENTADO (não corrigida nesta rodada) → o "pedalando" ainda vai mostrar o pé dentro;
# os pulos (bunny hop) e o pedalar em pé/sprint (Shift) é que devem dar dentro ≤ 1 mm.
# t02 — prova5 (rodada 5): contato pé×pedal NA MALHA com a medida corrigida + pulos só com o Pedalar pronto.
# Play JÁ aberto com a cidade; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
rm -f agentes_12-11/t02_manobras_bike1/rodada5/play_prova5_pronto.txt
bash rs.sh t02_prova5.cs 60
for i in $(seq 1 36); do [ -f agentes_12-11/t02_manobras_bike1/rodada5/play_prova5_pronto.txt ] && break; sleep 10; done
cat agentes_12-11/t02_manobras_bike1/rodada5/play_prova5_pronto.txt
grep -a "montado\|pedalando (amostra\|no ar,\|-> Espaço\|!!\|-- pulo" agentes_12-11/t02_manobras_bike1/rodada5/play_prova5.txt | head -30
