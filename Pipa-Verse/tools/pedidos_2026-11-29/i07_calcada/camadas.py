# Calcadas_t18: por célula de 0,25 m, todas as faces de cima (y, submalha, triângulo). Acha (a) duas camadas sobrepostas
# (z-fighting / remendo por cima) e (b) furos (célula vazia cercada de calçada).
import numpy as np, pickle, collections
from sobreposicao import D, tops, RES
C=D["Calcadas_t18"]; pos=C["pos"]
L=collections.defaultdict(list)
for k in range(4):
    T=C["subs"][k]; a,b,c,ar,ny=tops(pos,T)
    for i in np.where((ny>0.9)&(ar>1e-6))[0]:
        P=np.array([a[i],b[i],c[i]]); x0,z0=P[:,[0,2]].min(0); x1,z1=P[:,[0,2]].max(0)
        v0=P[1]-P[0]; v1=P[2]-P[0]; d=v0[0]*v1[2]-v0[2]*v1[0]
        if abs(d)<1e-12: continue
        for gx in range(int(np.floor(x0/RES)),int(np.floor(x1/RES))+1):
            for gz in range(int(np.floor(z0/RES)),int(np.floor(z1/RES))+1):
                px,pz=(gx+.5)*RES,(gz+.5)*RES
                u=((px-P[0][0])*v1[2]-(pz-P[0][2])*v1[0])/d; v=(v0[0]*(pz-P[0][2])-v0[2]*(px-P[0][0]))/d
                if u>=-1e-6 and v>=-1e-6 and u+v<=1+1e-6:
                    L[(gx,gz)].append((P[0][1]+u*v0[1]+v*v1[1],k,i))
duplas={key:v for key,v in L.items() if len(set(round(y,3) for y,_,_ in v))>1 or len(set((k,i) for _,k,i in v))>1 and len(v)>1}
print("células com mais de uma face de cima:",len(duplas))
cnt=collections.Counter()
for key,v in duplas.items():
    ys=sorted(y for y,_,_ in v); cnt[round(ys[-1]-ys[0],2)]+=1
print("diferença de altura entre camadas (m): ",cnt.most_common(15))
furos=[(gx,gz) for (gx,gz) in [(x+dx,z+dz) for (x,z) in L for dx,dz in((1,0),(-1,0),(0,1),(0,-1))] if (gx,gz) not in L and all((gx+a,gz+b) in L for a,b in((1,0),(-1,0),(0,1),(0,-1)))]
furos=sorted(set(furos)); print("furos (célula vazia cercada):",len(furos))
pickle.dump(dict(duplas=duplas,furos=furos),open("camadas.pkl","wb"))
