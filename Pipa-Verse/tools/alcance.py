import json,sys
L=json.load(open('predios_lista.json',encoding='utf-8-sig'))
planos=[]
for f,t in (('escadas_ferro_plano.json','F'),('escadas_laje_plano.json','L'),('escadas_mao_plano.json','M')):
    try: planos+=[(t,e) for e in json.load(open(f,encoding='utf-8-sig'))['escadas']]
    except FileNotFoundError: pass
def dentro(x,z,cx,m=0.0):
    return cx[0]-cx[2]/2-m<=x<=cx[0]+cx[2]/2+m and cx[1]-cx[3]/2-m<=z<=cx[1]+cx[3]/2+m
def grupo_em(x,z,y,m=1.2):
    best=None
    for p in L:
        if abs(p['topo']-y)<0.45 and any(dentro(x,z,c,m) for c in p['caixas']): best=p['id']
    return best
def tocam(a,b):
    for c in a['caixas']:
        for d in b['caixas']:
            if abs(c[0]-d[0])<=(c[2]+d[2])/2+0.35 and abs(c[1]-d[1])<=(c[3]+d[3])/2+0.35: return True
    return False
byid={p['id']:p for p in L}
viz={p['id']:[q['id'] for q in L if q['id']!=p['id'] and tocam(p,q)] for p in L}
esc=[]
for t,e in planos:
    if t=='M':                                       # escada de agarrar: pé na frente da parede, chega na laje atrás dela
        bx,bz=e['px']+e['nx']*0.5,e['pz']+e['nz']*0.5; tx,tz=e['px']-e['nx']*0.5,e['pz']-e['nz']*0.5
        base=grupo_em(bx,bz,e['chao']); topo=grupo_em(tx,tz,e['topo'],0.3)
        esc.append((t,e['predio'],base,topo)); continue
    s0=e['segmentos'][0]; sl=e['segmentos'][-1]
    base=grupo_em(s0['ax'],s0['az'],e['base']); topo=grupo_em(sl['ax'],sl['az'],e['topo'])
    if topo is None: topo=grupo_em(sl['ax'],sl['az'],e['topo'],2.5)
    esc.append((t,e['predio'],base,topo))
alc=set(); tipo={}
mud=True
while mud:
    mud=False
    for t,n,b,tp in esc:
        if tp is not None and tp not in alc and (b is None or b in alc): alc.add(tp); tipo[tp]=t; mud=True
    for g in list(alc):
        for v in viz[g]:
            if v not in alc and byid[v]['topo']-byid[g]['topo']<=2.4 and byid[g]['topo']-byid[v]['topo']<=6: alc.add(v); tipo[v]='vizinho'; mud=True
import collections
print('alcancaveis',len(alc),'de',len(L),collections.Counter(tipo.values()))
print('escadas sem telhado identificado:',[e for e in esc if e[3] is None])
fora=[p['id'] for p in L if p['id'] not in alc]
print('fora',len(fora),fora)
json.dump({'alc':sorted(alc),'fora':fora},open('alcance.json','w'))
