import pickle, json, re, sys, collections, numpy as np, os
from shapely.geometry import Polygon
from shapely.ops import unary_union
sys.path.insert(0, os.path.dirname(__file__))
T2=os.path.dirname(os.path.abspath(__file__))
vila,fids=pickle.load(open(os.path.join(T2,'vila2.pkl'),'rb'))
paths=dict(l.split('\t') for l in open(os.path.join(T2,'guid_paths.txt')).read().splitlines())
BASE=r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
import subprocess
cache={}
def malha(mesh):
    fid,g=mesh
    if g=='f0a24576993e8be4292d67d91fbdc6df':
        n=fids.get(fid); return vila.get(n) if n else None
    if g not in paths: return None
    if g not in cache:
        p=os.path.join(BASE,paths[g][2:]); tmp=os.path.join(T2,'tmp_m.pkl')
        subprocess.run([sys.executable,os.path.join(T2,'ler_vila.py'),p,tmp],capture_output=True)
        o,f=pickle.load(open(tmp,'rb')); cache[g]=list(o.values())[0] if len(o)==1 else o.get(f.get(fid))
    return cache[g]
r=json.load(open(os.path.join(T2,'vila_cena.json')))
casas=collections.defaultdict(list)
for x in r:
    m=re.match(r"(Casa_G\d+)_",x['nome'])
    if m and x['mesh'] and x['ativo']=='1' and x['ren']=='1': casas[m.group(1)].append(x)
def ups(P,T):
    a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]
    nv=np.cross(b-a,c-a); ar=np.linalg.norm(nv,axis=1)/2; nn=nv/np.maximum(2*ar[:,None],1e-12)
    out=collections.defaultdict(list)
    for i in np.where((nn[:,1]>0.98)&(ar>1e-5))[0]:
        y=round(float((a[i,1]+b[i,1]+c[i,1])/3),2)
        out[y].append(Polygon([(a[i,0],a[i,2]),(b[i,0],b[i,2]),(c[i,0],c[i,2])]).buffer(0))
    return {y:unary_union(v) for y,v in out.items()}
res=[]
for casa,objs in sorted(casas.items()):
    U={}
    for x in objs:
        mm=malha(x['mesh'])
        if mm is None: continue
        P,T=mm; 
        if not T: continue
        if x['rot']!=['0','0','0','1'] or x['esc']!=['1','1','1']:
            if not ('Caixa' in x['nome'] or 'Porta' in x['nome'] or 'Janela' in x['nome']): pass
            continue
        P=P+np.array([float(v) for v in x['pos']])
        U[x['nome']]=ups(P,np.vstack(T))
    lajes=[k for k in U if '_Laje' in k]
    for k,ys in U.items():
        if not re.search(r"_(Paredes|Tijolo)",k): continue
        for y,cap in ys.items():
            if cap.area<1: continue
            acima=unary_union([g for kk,yy in U.items() for y2,g in yy.items() if y2>y+0.005 and kk!=k])
            exp=cap.difference(acima.buffer(0.002))
            pecas=[g for g in (exp.geoms if hasattr(exp,'geoms') else [exp]) if g.area>0.5]
            if pecas:
                a=sum(g.area for g in pecas)
                res.append(dict(casa=casa,parede=k,y=y,laje=lajes,area=round(a,2),pecas=[[list(map(lambda v:round(v,2),c)) for c in g.exterior.coords] for g in pecas]))
json.dump(res,open(os.path.join(T2,'furos_cena.json'),'w'),indent=1)
for x in res: print(x['casa'],x['parede'],x['y'],x['laje'],x['area'])
print(len(res),'tampas expostas,',len({x['casa'] for x in res}),'casas, area',round(sum(x['area'] for x in res),1))
