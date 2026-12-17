import numpy as np, pickle, collections
from sobreposicao import raster, D, RES
from mundo import GO, MR
MATS=pickle.load(open("mats.pkl","rb"))
H=pickle.load(open("raster_calcada.pkl","rb"))
P=D["Preenchimento_frestas_t18"]
mr=[x for g,t in GO.items() if t["nome"]=="Preenchimento_frestas" and g in MR for x in [MR[g]]][0]
res={}
for k in range(len(P["subs"])):
    F=raster(P["pos"],P["subs"],[k])
    nome=MATS.get(mr[k][1],"?").replace("\\","/").split("/")[-1]
    sob=[(key,F[key][0]-H[key][0]) for key in F if key in H]
    dy=np.array([d for _,d in sob]) if sob else np.zeros(0)
    res[k]=dict(nome=nome,cel=len(F),sob=sob)
    print("%2d %-28s fill %7.0f m²  sobre calçada %7.0f m²  dy: acima>+5mm %6.0f m², ±5mm %6.0f m², abaixo %6.0f m²"%(k,nome,len(F)*RES*RES,len(sob)*RES*RES,(dy>0.005).sum()*RES*RES,(abs(dy)<=0.005).sum()*RES*RES,(dy<-0.005).sum()*RES*RES))
pickle.dump(res,open("preench_sobre.pkl","wb"))
