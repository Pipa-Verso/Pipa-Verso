#!/bin/sh
# P01c 24/11: versão final da saída no arquivo LEVE: parte da versão das 10:19 (arquivo de aprovação), aplica o ajuste mínimo
# de arrasto (saida_ajuste.py, calculado pelo trilha_otima.py), limite do tornozelo, reparo e mede. Guarda de memória no cadeia4.
cd "$(dirname "$0")"
sh cadeia4.sh leve_sai_1019.py saida_ajuste.py limite_suave_sai.py reparo.py limite_suave_sai.py reparo.py medir_depois_es.py emendas_medir.py > cadeia.log 2>&1
cat cadeia.log | cut -c1-200
grep "conferência\|biomecânica\|pronto" cadeia_saida_ajuste.py.txt | cut -c1-400
tail -1 cadeia_limite_suave_sai.py.txt | cut -c1-400; tail -2 cadeia_reparo.py.txt | cut -c1-400
python conferir.py > conferir_saida.txt 2>&1; grep "PASSA\|FALHA" conferir_saida.txt
grep -A2 "^xl_remar_sai" conferir_saida.txt | grep depois | cut -c1-1500
grep -A1 "^_v2 laço→saída\|^_v2 saída→andar" cadeia_emendas_medir.py.txt | cut -c1-520
