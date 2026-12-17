import json,collections,sys
arq=sys.argv[1] if len(sys.argv)>1 else 'varredura.jsonl'
L=[json.loads(l) for l in open(arq,encoding='utf-8')]
F=[x for x in L if x['flut']]
print('total',len(L),'flut',len(F)); print(collections.Counter(x['g'].split('/')[-1] for x in F))
for x in sorted(F,key=lambda x:-x['p50']):
  print(f"{x['g'].split('/')[-1][:14]:14} {x['u'][:40]:40} c={x['centro'][0]:.1f},{x['centro'][2]:.1f} base={x['base']:.2f} n={x['cont']} f={x['frac']:.2f} p25={x['p25']*1000:.0f} p50={x['p50']*1000:.0f} p90={x['p90']*1000:.0f} chao={x['chao'][:70]} | {x['piores'][:90]}")
