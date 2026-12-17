# conferência exata (Ericson) nos dois sentidos, em amostras densas, no espaço do mundo (escala do uso)
import numpy as np, sys, json
from ler import ler
from distancia import distancia
D="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/"
def amostra(v,t,n,rng):
    q=v[t]; ar=np.linalg.norm(np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]),axis=1)/2
    f=rng.choice(len(t),n,p=ar/ar.sum()); r1=np.sqrt(rng.random(n)); r2=rng.random(n)
    P=q[f,0]*(1-r1)[:,None]+q[f,1]*(r1*(1-r2))[:,None]+q[f,2]*(r1*r2)[:,None]
    c=q.mean(1)
    return np.concatenate([P,c,v])
for k in sys.argv[1:]:
    M=None
    for l in open(D+"usos.tsv",encoding='utf-8'):
        if l.startswith(k): M=np.array([float(x) for x in l.split('\t')[3:15]]).reshape(3,4); break
    vo,to=ler(D+"malhas/"+k+".bin"); vn,tn=ler(D+"novas/"+k+".bin")
    vo=vo@M[:,:3].T+M[:,3]; vn=vn@M[:,:3].T+M[:,3]
    rng=np.random.default_rng(5)
    a=distancia(amostra(vo,to,300000,rng),vn,tn,0.5); b=distancia(amostra(vn,tn,300000,rng),vo,to,0.5)
    print(json.dumps(dict(chave=k, o2n_max_cm=round(a.max()*100,2), o2n_pct_2cm=round(100*(a>0.02).mean(),4), n2o_max_cm=round(b.max()*100,2), n2o_pct_2cm=round(100*(b>0.02).mean(),4))))
