#!/bin/sh
# P01c 24/11: saída refeita com os pés sem arrasto, no arquivo LEVE, de uma vez (regera entrada+saída, emendas, pés, braços,
# limite, reparo e mede). Para sozinho em erro, com .PARAR_MEMORIA ou com menos de 7 GB livres; grava a cópia leve a cada passo.
cd "$(dirname "$0")"
sh cadeia4.sh rodar_entra_sai.py e2_exato.py saida_pouso.py bracos_sai.py limite_final.py reparo.py medir_depois_es.py emendas_medir.py deslize_medir.py > cadeia.log 2>&1
cat cadeia.log | cut -c1-200
grep -v "^sentido\|^altura\|^medindo" cadeia_saida_pouso.py.txt | cut -c1-300
grep "^antes\|^braço" cadeia_bracos_sai.py.txt | cut -c1-400
tail -1 cadeia_limite_final.py.txt | cut -c1-400; tail -2 cadeia_reparo.py.txt | cut -c1-400
python conferir.py | grep -A2 "xl_remar_sai\|xl_remar_entra" | grep -v "antes " | cut -c1-600
grep -A1 "^_v2 laço→saída\|^_v2 saída→andar" cadeia_emendas_medir.py.txt | cut -c1-520
grep "TREMOR depois" cadeia_medir_depois_es.py.txt | cut -c1-260
PYTHONIOENCODING=utf-8 python deslize_tabela.py | cut -c1-230
