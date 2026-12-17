# Faixas amarelas DUPLAS contínuas (coletora 1+1 / 2+2): ilhas longas da Sinalizacao_amarela com outra paralela a 0,24 m.
import numpy as np, pickle, collections
from malha_unity import ler, ilhas
from analisar import tris_sub
B=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/"
m=ler(B+"R1_MalhaViaria_Sinalizacao_amarela.asset"); P=m["pos"]
T=np.vstack([tris_sub(m,k) for k in range(len(m["subs"])) if len(tris_sub(m,k))])
segs=[]
for il in ilhas(P,T):
    v=P[T[il]].reshape(-1,3)[:,[0,2]]; c=v.mean(0); u,s,vt=np.linalg.svd(v-c,full_matrices=False)
    d=vt[0]; pr=(v-c)@d; L=pr.max()-pr.min(); w=np.ptp((v-c)@vt[1])
    if L>1.5 and w<0.3: segs.append((c,d,L))
print("traços longos:",len(segs))
C=np.array([s[0] for s in segs]); D=np.array([s[1] for s in segs])
duplas=[]
for i,(c,d,L) in enumerate(segs):
    n=np.array([-d[1],d[0]])
    for j in range(len(segs)):
        if j<=i: continue
        dc=C[j]-c
        if abs(abs(D[j]@d)-1)<0.01 and abs(dc@n)<0.4 and 0.15<abs(dc@n) and abs(dc@d)<max(L,segs[j][2])/2:
            duplas.append(((c+C[j])/2,d,min(L,segs[j][2])))
print("duplas:",len(duplas), "comprimento total %.0f m"%sum(x[2] for x in duplas))
pickle.dump(duplas,open("duplas.pkl","wb"))
g=collections.defaultdict(float)
for c,d,L in duplas: g[(int(c[0]//50)*50,int(c[1]//50)*50,"EW" if abs(d[0])>abs(d[1]) else "NS")]+=L
for k,v in sorted(g.items()): print(k,"%.0f m"%v)
