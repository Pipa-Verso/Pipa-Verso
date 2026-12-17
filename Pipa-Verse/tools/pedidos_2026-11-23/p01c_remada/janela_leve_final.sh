#!/bin/sh
# P01c 24/11: último passo na cópia LEVE (≈ 1 GB, ~6 min): acerto fino do shape da entrada (trilha_fino.py já calculado em
# trilha_xl_remar_entra.json), reparo, medir as 4 ações, emendas, tornozelo exato; grava a cópia leve; depois conferir e tabelas.
# Antes: Blender AO VIVO aberto na cópia leve. Para sozinho com .PARAR_MEMORIA ou menos de 7 GB livres.
cd "$(dirname "$0")"
sh cadeia4.sh ajuste_entra.py reparo.py medir_andar_v2.py medir_depois.py medir_depois_es.py emendas_medir.py torn_4.py > cadeia.log 2>&1
cat cadeia.log | cut -c1-80
grep "reparos" cadeia_reparo.py.txt | cut -c1-160
grep "^TORN" cadeia_torn_4.py.txt
python conferir.py > conferir_saida.txt 2>&1; grep "PASSA\|FALHA" conferir_saida.txt | tr '\n' ' '; echo
grep -A1 "^_v2" cadeia_emendas_medir.py.txt | grep -v "^--" | cut -c1-470
