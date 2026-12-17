# P02: simula (Python, sem Unity) o mesmo recorte do p02_aplicar.cs numa malha .asset e confere área tirada e sobra dentro do furo.
import sys
from ler_malha import ler
X0,X1,Z0,Z1=648.3,665.7,99.5,112.5
def clip(poly,P,eixo,val,menor):
    o=[];n=len(poly)
    def c(w): p=[sum(P[k][e]*w[k] for k in range(3)) for e in range(3)]; return p[eixo]
    for i in range(n):
        A=poly[i];B=poly[(i+1)%n]; da=c(A)-val; db=c(B)-val
        if not menor: da,db=-da,-db
        ia,ib=da<=0,db<=0
        if ia:o.append(A)
        if ia!=ib:
            t=da/(da-db); o.append(tuple(A[k]+(B[k]-A[k])*t for k in range(3)))
    return o
def area(a,b,c): return abs((b[0]-a[0])*(c[2]-a[2])-(c[0]-a[0])*(b[2]-a[2]))/2
nome,pos,tris,uv,_=ler(sys.argv[1])
aa=ad=0;rem=cor=0;novos=[]
for t in tris:
    P=[pos[i] for i in t]; xs=[p[0] for p in P]; zs=[p[2] for p in P]
    if max(xs)<=X0 or min(xs)>=X1 or max(zs)<=Z0 or min(zs)>=Z1: novos.append(P); continue
    aa+=area(*P); T0=[(1,0,0),(0,1,0),(0,0,1)]
    meio=clip(clip(T0,P,0,X0,False),P,0,X1,True)
    pcs=[clip(T0,P,0,X0,True),clip(T0,P,0,X1,False),clip(meio,P,2,Z0,True),clip(meio,P,2,Z1,False)]
    if min(xs)>=X0 and max(xs)<=X1 and min(zs)>=Z0 and max(zs)<=Z1: rem+=1
    else: cor+=1
    for pc in pcs:
        q=[tuple(sum(P[k][e]*w[k] for k in range(3)) for e in range(3)) for w in pc]
        for f in range(1,len(q)-1):
            if area(q[0],q[f],q[f+1])>1e-6: ad+=area(q[0],q[f],q[f+1]); novos.append([q[0],q[f],q[f+1]])
dentro=sum(1 for P in novos if X0+.01<sum(p[0] for p in P)/3<X1-.01 and Z0+.01<sum(p[2] for p in P)/3<Z1-.01)
print(nome[-40:],'removidos',rem,'recortados',cor,'area tirada %.2f'%(aa-ad),'sobra dentro',dentro)
