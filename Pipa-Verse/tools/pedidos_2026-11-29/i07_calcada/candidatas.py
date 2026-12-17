# Trechos de faixa amarela dupla com calçada de um lado e NADA (sem calçada nem asfalto) depois dela por >= 30 m.
import numpy as np, pickle, collections
from malha_unity import ler
from analisar import tris_sub
B=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/"
H=pickle.load(open("raster_calcada.pkl","rb"))
asf=ler(B+"R1_MalhaViaria_Asfalto.asset"); A=set()
for k in range(len(asf["subs"])):
    T=tris_sub(asf,k); c=asf["pos"][T].mean(1)
    for x,z in c[:,[0,2]]: A.add((int(x//2),int(z//2)))
am=ler(B+"R1_MalhaViaria_Sinalizacao_amarela.asset"); P=am["pos"]
res=collections.Counter()
for k in range(len(am["subs"])):
    T=tris_sub(am,k)
    for t in T[::4]:
        p=P[t]; c=p.mean(0); e=[np.linalg.norm(p[i]-p[j]) for i,j in((0,1),(1,2),(2,0))]; i=int(np.argmax(e)); a,b=p[[(0,1),(1,2),(2,0)][i][0]],p[[(0,1),(1,2),(2,0)][i][1]]
        d=(b-a)[[0,2]]; L=np.linalg.norm(d)
        if L<1: continue
        n=np.array([-d[1],d[0]])/L
        for s in (1,-1):
            calc=False; aberto=0
            for r in np.arange(3,45,1.0):
                q=c[[0,2]]+s*n*r; key=(int(np.floor(q[0]/.25)),int(np.floor(q[1]/.25)))
                ins=key in H; asfq=(int(q[0]//2),int(q[1]//2)) in A
                if ins: calc=True; aberto=0; continue
                if calc and not asfq: aberto+=1
                elif calc and asfq: break
            if calc and aberto>=30: res[(int(c[0]//20)*20,int(c[2]//20)*20,s)]+=1
for (x,z,s),n in sorted(res.items()): print("x %4d z %4d lado %+d  n=%d"%(x,z,s,n))
