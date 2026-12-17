#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
L=agentes_12-11/rodada15_aplicar.log; echo "==== $(date +%T) rodada15" >> $L
for s in t02_manobras_bike1/rodada6_parado/aplicar.sh t17_andar/rodada11_degraus/aplicar.sh; do echo "== $s" >> $L; bash agentes_12-11/$s >> $L 2>&1; echo "saida=$?" >> $L; done
echo "== correr_pipa + clipes do FBX no avatar real" >> $L
bash agentes_12-11/t17_andar/rodada11_correr_pipa/aplicar.sh gerar morador_correr_pipa andar pegar_chao pular_correndo recolher boiar nadar reacao_cambalear reacao_cair reacao_levantar cadeira_sentar cadeira_sentado cadeira_levantar subir_escada descer_escada travessia_045 travessia_085 travessia_135 travessia_200 >> $L 2>&1; echo "saida=$?" >> $L
