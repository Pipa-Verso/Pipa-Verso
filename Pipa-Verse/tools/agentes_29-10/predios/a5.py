import json,collections
L=[json.loads(l) for l in open('levantamento.jsonl',encoding='utf-8')]
U={d['i']:d for d in L if 'i' in d}
G=lambda d:d['g'].split('/')[-2]
res=[]
for d in U.values():
  if G(d)=='Vila_Casas': continue
  base=d['bmin'][1]; gaps=[]
  for s in d['chao']:
    below=[h[0] for h in s[2] if h[0]<=base+1.0]
    if below: gaps.append(base-max(below))
  if not gaps: continue
  res.append((d,min(gaps),max(gaps),len(gaps)))
fl=[r for r in res if r[1]>0.02]
print('flutua em todos os pontos:',len(fl),collections.Counter(G(r[0]) for r in fl))
for r in sorted(fl,key=lambda r:-r[1]): print('  %-55s vão %.2f..%.2f n=%d'%(r[0]['p'].split('/')[-1][:55],r[1],r[2],r[3]))
pa=[r for r in res if r[1]<=0.02 and r[2]>0.10]
print('vão parcial >10cm:',len(pa),collections.Counter(G(r[0]) for r in pa))
for r in sorted(pa,key=lambda r:-r[2]): print('  P %-55s vão %.2f..%.2f'%(r[0]['p'].split('/')[-1][:55],r[1],r[2]))
