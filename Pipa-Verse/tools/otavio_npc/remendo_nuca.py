# Remendo da nuca (peca do Otavio): faces da pele3 na nuca, vertices coincidentes soldados,
# normais suaves atravessando a costura, 0,2 mm para fora. Borda do remendo com a normal original.
import numpy as np
from scipy.spatial import cKDTree
V=[];VN=[];VT=[];F=[]
for l in open('pele3.obj',encoding='utf8',errors='ignore'):
    if l.startswith('v '): x,y,z=map(float,l.split()[1:4]); V.append((x,-z,y))
    elif l.startswith('vn '): x,y,z=map(float,l.split()[1:4]); VN.append((x,-z,y))
    elif l.startswith('vt '): VT.append(tuple(map(float,l.split()[1:3])))
    elif l.startswith('f '): F.append([tuple(int(q)-1 for q in t.split('/')) for t in l.split()[1:]])
V=np.array(V);VN=np.array(VN); cx,cy=-0.5007,0.049
# soldar
rep=np.arange(len(V))
for a,b in cKDTree(V).query_pairs(1e-6): rep[max(a,b)]=rep[min(a,b)]
for i in range(len(rep)):
    while rep[rep[i]]!=rep[i]: rep[i]=rep[rep[i]]
# normal suave (peso por angulo) na malha soldada inteira
N=np.zeros_like(V)
for f in F:
    ids=[rep[t[0]] for t in f]
    for k in range(len(ids)):
        a,b,c=V[ids[k-1]],V[ids[k]],V[ids[(k+1)%len(ids)]]
        e1=a-b;e2=c-b; n=np.cross(e2,e1); ln=np.linalg.norm(n)
        if ln==0: continue
        ang=np.arccos(np.clip(e1@e2/np.linalg.norm(e1)/np.linalg.norm(e2),-1,1))
        N[ids[k]]+=n/ln*ang
N/=np.linalg.norm(N,axis=1)[:,None]+1e-12
# a orientacao: para fora (mesmo lado da normal exportada)
for i in range(len(V)):
    if N[rep[i]]@VN[i]<0: N[rep[i]]*=-1
# faces da nuca
def dentro(p): return p[1]>cy-0.035 and 1.14<p[2]<1.345 and (abs(p[0]-cx)<0.072 or (abs(p[0]-cx)<0.079 and p[2]<1.312))
FS=[f for f in F if all(dentro(V[t[0]]) for t in f)]
usados=sorted({rep[t[0]] for f in FS for t in f})
# borda do remendo
from collections import Counter
E=Counter()
for f in FS:
    ids=[rep[t[0]] for t in f]
    for a,b in zip(ids,ids[1:]+ids[:1]): E[tuple(sorted((a,b)))]+=1
borda={v for e,c in E.items() if c==1 for v in e}
# vertices da costura (tinham par) dentro do remendo e na borda
cost={rep[i] for i in range(len(V)) if rep[i]!=i}
print('faces',len(FS),'vertices',len(usados),'borda',len(borda),'costura dentro',len(cost&set(usados)),'costura na borda',len(cost&borda))
# normal final: borda = normal exportada original; interior = suave, mistura por distancia a borda
B=np.array([V[v] for v in borda]); tb=cKDTree(B)
orig={}
for i in range(len(V)): orig.setdefault(rep[i],VN[i])
idx={v:k for k,v in enumerate(usados)}
OUT=[];NO=[]
for v in usados:
    d,_=tb.query(V[v]); w=np.clip(d/0.008,0,1)
    n=(1-w)*orig[v]+w*N[v]; n/=np.linalg.norm(n)
    OUT.append(V[v]+N[v]*0.0002); NO.append(n)
uvof={}
for f in FS:
    for t in f: uvof.setdefault(rep[t[0]],VT[t[1]] if len(t)>1 else (0.5,0.5))
with open('remendo_nuca.obj','w') as f:
    f.write('o Otavio_RemendoNuca\n')
    for (x,y,z),v in zip(OUT,usados): f.write(f'v {x:.6f} {z:.6f} {-y:.6f}\n')
    for v in usados: u=uvof[v]; f.write(f'vt {u[0]:.6f} {u[1]:.6f}\n')
    for x,y,z in NO: f.write(f'vn {x:.6f} {z:.6f} {-y:.6f}\n')
    for fc in FS:
        ids=[idx[rep[t[0]]]+1 for t in fc]
        f.write('f '+' '.join(f'{a}/{a}/{a}' for a in ids)+'\n')
# angulo entre normais exportadas dos dois lados da costura (diagnostico)
mx=0
for a,b in cKDTree(V).query_pairs(1e-6):
    if dentro(V[a]): mx=max(mx,np.degrees(np.arccos(np.clip(VN[a]@VN[b],-1,1))))
print('salto de normal na costura (graus, max):',round(mx,1))
print('costura na borda (z, ang):',sorted((round(V[v][2],4),round(float(np.degrees(np.arctan2(V[v][1]-cy,V[v][0]-cx))))) for v in cost&borda))
print('z min remendo',round(min(p[2] for p in OUT),4))
for a,b in cKDTree(V).query_pairs(1e-6):
    if dentro(V[a]):
        g=np.degrees(np.arccos(np.clip(VN[a]@VN[b],-1,1)))
        print('par',V[a].round(4),'ang',round(float(np.degrees(np.arctan2(V[a][1]-cy,V[a][0]-cx)))),'salto',round(g,1))
