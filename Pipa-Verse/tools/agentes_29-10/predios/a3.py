import json,collections,re
L=[json.loads(l) for l in open('levantamento.jsonl',encoding='utf-8')]
U=[d for d in L if 'i' in d and 'Vila_Casas' not in d['g']]
def norm(r): return [((x+180)%360)-180 for x in r]
for d in U:
  r=norm(d['rot'])
  if abs(r[0])>1 or abs(r[2])>1: print('TILT',d['p'],d['rot'])
# por grupo e malha: distribuição upW
g=collections.defaultdict(list)
for d in U: g[(d['g'].split('/')[-2], tuple(d['malhas'][:1]))].append(round(d['upW'],2))
for k,v in sorted(g.items()): 
  c=collections.Counter(v)
  if len(c)>1 and k[0]!="PrediosNovos": print(k, len(v), c.most_common(5))
