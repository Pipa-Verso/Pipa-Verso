import json,sys
r=json.load(open(sys.argv[1] if len(sys.argv)>1 else 'conferencia_reu.json',encoding='utf-8'))
for k,v in r.items():
  if k=='biomecanica':
    print('BIO',v['resumo'][:1800]); print('n_fora',v['n_fora'])
    print('PIOR', {kk:vv for kk,vv in v['pior'].items()}); continue
  print(k, json.dumps(v,ensure_ascii=False)[:1200])
