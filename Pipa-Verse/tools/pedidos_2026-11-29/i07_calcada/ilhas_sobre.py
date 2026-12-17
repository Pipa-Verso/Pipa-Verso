# Ilhas (pedaços conexos) do Preenchimento_frestas e do Calcada_encosto que ficam ACIMA do piso visível: área total da ilha,
# quanto dela tem piso embaixo (se sair, não abre buraco) e quanto fica acima.
import numpy as np, pickle, sys
from malha_unity import ler, ilhas
from analisar import tris_sub
from sobreposicao import raster
B=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/"
furos=pickle.load(open("furos_por_malha.pkl","rb"))
H=pickle.load(open("raster_calcada.pkl","rb"))
alvo={"Preench":("Preenchimento_frestas_t18",2),"Encosto":("Calcada_encosto_T1_t18",0)}
res=[]
for nome,(arq,k) in alvo.items():
    cel=set(c for c,_ in furos.get((nome,k),[]))
    if not cel: continue
    m=ler(B+arq+".asset"); T=tris_sub(m,k); P=m["pos"]
    for il in ilhas(P,T):
        F=raster(P,[T[il]],[0])
        if not (set(F)&cel): continue
        sob=sum(1 for c in F if c in H); acima=sum(1 for c in F if c in H and F[c][0]>H[c][0]-0.0005)
        c=P[T[il]].reshape(-1,3)
        res.append((nome,k,len(il),len(F)/16,sob/16,acima/16,c.min(0).round(2),c.max(0).round(2),[int(i) for i in il]))
        print("%s sub%d ilha %d tri  área %.2f m²  com piso embaixo %.2f m²  acima do piso %.2f m²  caixa %s..%s"%res[-1][:8])
pickle.dump(res,open("ilhas_sobre.pkl","wb"))
