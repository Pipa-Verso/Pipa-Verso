#!/bin/sh
# P01c 24/11: tudo o que roda no arquivo LEVE (≈1 GB) na janela de Blender dada pelo coordenador, de uma vez.
# Antes: abrir o Blender AO VIVO no APROVAR_skate_remada_2026-11-23_trabalho_leve.blend. Para sozinho em erro ou .PARAR_MEMORIA.
cd "$(dirname "$0")"
sh cadeia4.sh leve_andar.py saida_pouso.py limite_final.py reparo.py medir_depois_es.py emendas_medir.py deslize_medir.py > cadeia.log 2>&1
cat cadeia.log | cut -c1-200
grep "aceleração prevista\|caminho\|^q[0-9]\|salto q25" cadeia_saida_pouso.py.txt | cut -c1-260
tail -1 cadeia_limite_final.py.txt | cut -c1-300; tail -5 cadeia_reparo.py.txt | cut -c1-300
python conferir.py | grep -A2 "xl_remar_sai\|xl_remar_entra" | grep -v "antes " | cut -c1-600
grep -A1 "^_v2 laço→saída" cadeia_emendas_medir.py.txt | cut -c1-520
grep "TREMOR depois" cadeia_medir_depois_es.py.txt | cut -c1-260
grep "pé [ED]:\|(quadro" cadeia_deslize_medir.py.txt | cut -c1-400
