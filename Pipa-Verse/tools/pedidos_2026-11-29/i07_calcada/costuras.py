# Costuras da calçada: arestas de face de cima usadas por UMA só face (por posição, 0,1 mm) que têm calçada dos dois lados
# = emenda com vértice em T / fresta (é por elas que o céu/parede de baixo aparece em pontinhos).
import numpy as np, pickle, collections, sys
from sobreposicao import D, tops
nome=sys.argv[1] if len(sys.argv)>1 else "Calcadas_t18"
C=D[nome]; pos=C["pos"]; H=pickle.load(open("raster_calcada.pkl","rb"))
q=np.round(pos*10000).astype(np.int64)
ar_=collections.Counter(); dono={}
for k in range(min(4,len(C["subs"]))):
    T=C["subs"][k]; a,b,c,ar,ny=tops(pos,T)
    for i in np.where((ny>0.9)&(ar>1e-7))[0]:
        t=T[i]
        for u,v in ((t[0],t[1]),(t[1],t[2]),(t[2],t[0])):
            e=tuple(sorted((tuple(q[u]),tuple(q[v])))); ar_[e]+=1; dono[e]=k
bord=[e for e,n in ar_.items() if n==1]
print("arestas de borda (faces de cima):",len(bord))
def tem(x,z): return (int(np.floor(x/0.25)),int(np.floor(z/0.25))) in H
inter=[]
for e in bord:
    p0=np.array(e[0])/1e4; p1=np.array(e[1])/1e4; d=p1-p0; L=np.hypot(d[0],d[2])
    if L<1e-4: continue
    n=np.array([-d[2],d[0]])/L; m=(p0+p1)/2
    if tem(m[0]+n[0]*0.3,m[2]+n[1]*0.3) and tem(m[0]-n[0]*0.3,m[2]-n[1]*0.3): inter.append((m[0],m[1],m[2],L,dono[e]))
inter=np.array(inter); print("arestas de borda com calçada dos dois lados (costura interna):",len(inter), "comprimento total %.0f m"%inter[:,3].sum())
np.save("costuras_%s.npy"%nome,inter)
