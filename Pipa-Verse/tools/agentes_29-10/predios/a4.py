import json,collections,re
L=[json.loads(l) for l in open('levantamento.jsonl',encoding='utf-8')]
U=[d for d in L if 'i' in d and 'Vila_Casas' not in d['g']]
GR=re.compile(r'^(Chao|inst24|Quadras_novas_lotes|Asfalto|Calcada|Piso|Patamar|Alameda|Pracas|Praca_piso|Praca_Piso|Rua|R2_|LN_R1|Preenchimento|Trilha|Canteiros|Box)')
out=[]
for d in U:
  base=d['bmin'][1]; gs=[]; nomes=[]
  for s in d['chao']:
    g=None
    for h in s[2]:
      if h[1].startswith('U'): continue
      if GR.match(h[1]) and h[0] < base+6: g=h; break
    if g: gs.append(g[0]); nomes.append(g[1])
  if not gs: out.append((d,None,None,None,[])); continue
  out.append((d,base-min(gs),max(gs)-base,base-max(gs),nomes))
for nome,grp in [('FLUTUA (base acima do chão mais baixo >2cm)',lambda o:o[1] is not None and o[1]>0.02)]:
  sel=[o for o in out if grp(o)]
  print(nome,len(sel)); c=collections.Counter(o[0]['g'].split('/')[-2] for o in sel); print(c)
  # quantos flutuam em todo o contorno (base acima do chão mais ALTO)
  tot=[o for o in sel if o[3]>0.02]; print(' flutua inteiro:',len(tot),collections.Counter(o[0]['g'].split('/')[-2] for o in tot))
  for o in sorted(tot,key=lambda o:-o[3])[:40]: print('  ',o[0]['p'].split('/')[-1][:45],'vão mín',round(o[3],2),'máx',round(o[1],2),set(o[4]))
nog=[o for o in out if o[1] is None]; print('sem chão achado',len(nog),collections.Counter(o[0]['g'].split('/')[-2] for o in nog))
bur=[o for o in out if o[2] is not None and o[2]>0.5]; print('enterrado >0.5 em algum ponto',len(bur),collections.Counter(o[0]['g'].split('/')[-2] for o in bur))
print('---- Laje')
for o in out:
  g=o[0]['g']
  if 'LajeNova' in g or 'Bairro_LajeNova' in g:
    d=o[0]
    if o[1] is None or o[1]>0.02 or o[2]>0.3: print(d['p'].split('/')[-1][:40], 'base',round(d['bmin'][1],2),'acimaMin',o[1] and round(o[1],2),'enterr',o[2] and round(o[2],2), [ (round(h[0],2),h[1][:18]) for s in d['chao'][:5] for h in s[2][:2]])
import statistics
v=[o[1] for o in out if o[1] is not None and 'Favela' in o[0]['g']]; print('favela acimaMin quantis', sorted(v)[::17])
v=[o[2] for o in out if o[2] is not None and 'Favela' in o[0]['g']]; print('favela enterr quantis', sorted(v)[::17])
