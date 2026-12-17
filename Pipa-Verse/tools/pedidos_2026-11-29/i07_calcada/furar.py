# "Furos" de cima: onde OUTRA malha de chão fica acima (≥ 0) da face de cima do piso visível (calçada, lotes, praças)
# = pontinhos/pedaços de outra malha aparecendo no meio do piso. Lista por malha e por agrupamento de 20 m.
import numpy as np, pickle, collections, sys
from sobreposicao import raster
from malha_unity import ler
from analisar import tris_sub
from perfil import fontes, A
H=dict(pickle.load(open("raster_calcada.pkl","rb")))
B=A+"Cenario/ReeloCity/MalhaViaria/"
for f in ("LN_R1/R1_MalhaViaria_Quadras_novas_lotes.asset","Pracas_novas.asset","Lotes_predios_removidos_T1.asset"):
    m=ler(B+f); R=raster(m["pos"],[tris_sub(m,k) for k in range(len(m["subs"]))],range(len(m["subs"])))
    for key,(y,k) in R.items():
        if key not in H or y>H[key][0]: H[key]=(y,"L")
print("células de piso:",len(H))
cel4=set((gx//16,gz//16) for gx,gz in H)
out={}
for n,P,TT in fontes():
    if n in ("Calcadas","Lotes","Branca","Amarela"): continue
    for k,T in enumerate(TT):
        if not len(T): continue
        c=P[T].mean(1)
        sel=np.array([(int(np.floor(x/4)),int(np.floor(z/4))) in cel4 for x,z in c[:,[0,2]]]) if len(c) else np.zeros(0,bool)
        if not sel.any(): continue
        F=raster(P,[T[sel]],[0])
        fura=[(key,F[key][0]-H[key][0]) for key in F if key in H and F[key][0]>=H[key][0]-0.0005]
        if fura:
            out[(n,k)]=fura
            g=collections.Counter((int(key[0]*.25//20)*20,int(key[1]*.25//20)*20) for key,_ in fura)
            d=np.array([v for _,v in fura])
            print("%-10s sub%-2d %6d células (%.1f m²) dy méd %+.3f máx %+.3f  grupos:"%(n,k,len(fura),len(fura)/16,d.mean(),d.max()), g.most_common(6))
pickle.dump(out,open("furos_por_malha.pkl","wb"))
