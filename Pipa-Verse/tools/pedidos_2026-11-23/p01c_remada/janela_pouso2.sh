#!/bin/sh
# P01c 24/11: braços da saída + limite + reparo + medidas, no arquivo LEVE (depois do saida_pouso.py já aplicado e gravado).
cd "$(dirname "$0")"
sh cadeia4.sh bracos_sai.py limite_final.py reparo.py medir_depois_es.py emendas_medir.py deslize_medir.py > cadeia.log 2>&1
cat cadeia.log | cut -c1-200
grep "^antes\|^braço" cadeia_bracos_sai.py.txt | cut -c1-400
tail -1 cadeia_limite_final.py.txt | cut -c1-300; tail -2 cadeia_reparo.py.txt | cut -c1-300
python conferir.py | grep -A2 "xl_remar_sai\|xl_remar_entra" | grep -v "antes " | cut -c1-600
grep -A1 "^_v2 laço→saída\|^_v2 saída→andar" cadeia_emendas_medir.py.txt | cut -c1-520
grep "TREMOR depois" cadeia_medir_depois_es.py.txt | cut -c1-260
grep "sai_v2 pé\|(quadro" cadeia_deslize_medir.py.txt | cut -c1-400
