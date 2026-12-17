#!/bin/bash
# corrige e confere os clipes pedidos (padrão: os 7) no MEU Blender (porta 9877)
cd "$(dirname "$0")"
NOMES=("$@"); [ ${#NOMES[@]} -eq 0 ] && NOMES=(reacao_cambalear cadeira_sentar cadeira_sentado cadeira_levantar pegar_chao reacao_cair reacao_levantar)
for n in "${NOMES[@]}"; do
  echo "== $n"
  python bl.py run_$n.py | python -c "import json,sys; d=json.load(sys.stdin); print('  corr', {k:d[k] for k in ('L_mm','c_max_mm','dz_mm','passos','n_lim','limites','voltas_mm','tornozelo_ajustado','torn_ex')})"
  python bl.py v_$n.py | python -c "
import json,sys; d=json.load(sys.stdin)
for s in ('_ANTES','_CHAO1611'):
    r=d[s]; print('  ',s,'dentro',r['dentro_mm'],r['dentro_onde'],'tenis',r['tenis_min_mm'],'corpo',r['corpo_min_mm'],'maos',r['maos_min_mm'],'desl',r['deslize_max_mm_Left'],r['deslize_max_mm_Right'],'apoio',r['apoio_Left'],r['apoio_Right'],'col',r['colisao_mm'])
    print('     ',s,r['bio_resumo'].encode('ascii','replace').decode())
print('   mudanca',d['mudanca_mm'])
"
done
