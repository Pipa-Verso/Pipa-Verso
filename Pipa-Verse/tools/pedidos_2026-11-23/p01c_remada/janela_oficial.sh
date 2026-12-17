#!/bin/sh
# P01c 24/11: janela do ARQUIVO DE APROVAÇÃO (≈ 3 GB, ~12 min, só com o Unity fora do Play). Antes: Blender AO VIVO aberto em
# APROVAR_skate_remada_2026-11-23.blend. Leva as 4 ações v2 (corpo + shape) da cópia leve, confere as _APROVADA intactas, salva,
# mede as 4 ações, emendas e tornozelo, tira as fotos e deixa a tela parada (xl_remar_v2, quadro 32, calçado, vista nos pés).
cd "$(dirname "$0")"
E=../../../production/qa/evidence/pedidos_2026-11-23/p01c_remada; mkdir -p $E/versao_10h19_substituida; mv $E/*.png $E/*.jpg $E/versao_10h19_substituida/ 2>/dev/null
sh cadeia2.sh leve_devolver.py finalizar.py medir_andar_v2.py medir_depois.py medir_depois_es.py emendas_medir.py torn_4.py fotos_remar.py fotos_es.py fotos_sai_pes.py fotos_andar.py finalizar.py > cadeia.log 2>&1
python folhas_todas.py > folhas.log 2>&1
grep "^==\|PARAR\|ERRO" cadeia.log | cut -c1-80; grep "^TORN" cadeia_torn_4.py.txt
python conferir.py > conferir_saida.txt 2>&1; grep "PASSA\|FALHA" conferir_saida.txt | tr '\n' ' '; echo
