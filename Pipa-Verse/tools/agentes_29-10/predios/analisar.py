import json,collections,sys
L=[json.loads(l) for l in open('levantamento.jsonl',encoding='utf-8')]
U={d['i']:d for d in L if 'i' in d}
print(len(L), collections.Counter(d['g'] for d in L))
# orientação
inv=[d for d in U.values() if d['upW']<0.9]
print('ORIENT <0.9:',len(inv))
for d in sorted(inv,key=lambda d:d['upW'])[:40]: print(' ',d['p'][-60:],'upW',d['upW'],'upMin',d['upMin'],'rot',d['rot'],'esc',d['esc'])
