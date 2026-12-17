import json,collections,re
L=[json.loads(l) for l in open('levantamento.jsonl',encoding='utf-8')]
U=[d for d in L if 'i' in d]
def norm(r): return [((x+180)%360)-180 for x in r]
tilt=[d for d in U if abs(norm(d['rot'])[0])>1 or abs(norm(d['rot'])[2])>1]
print('tilt roots',len(tilt)); 
for d in tilt[:30]: print(' ',d['p'][-60:],d['rot'])
neg=[d for d in U if min(d['esc'])<0]; print('neg scale',len(neg))
c=collections.Counter()
for d in U:
  for s in d['chao']:
    for h in s[2]:
      if not h[1].startswith('U'): c[re.sub(r'[\d_.]+$','',h[1])]+=1
print(c.most_common(60))
