# Para cada malha de piso que não é a Calcadas: quanto dela cai sobre a calçada da MalhaViaria e a que altura relativa.
import pickle, numpy as np, re, sys
from malha_unity import ler
from analisar import tris_sub
from sobreposicao import raster
from mundo import *
H=pickle.load(open("raster_calcada.pkl","rb")); mapa=pickle.load(open("guids.pkl","rb"))
go2tr={t["go"]:k for k,t in TR.items() if not t["stripped"]}
alvo=re.compile(sys.argv[1])
res={}
for g,t in GO.items():
    if g not in MF or g not in go2tr or not alvo.search(t["nome"]): continue
    fid,guid=MF[g]; p=mapa.get(guid)
    if not p or not p.endswith(".asset") or fid!="4300000": continue
    P,Rq,S=mundo(go2tr[g])
    m=ler(p)
    if m["nv"]==0: continue
    pos=m["pos"]*np.array(S)
    pos=np.array([np.array(P)+qrot(Rq,v) for v in pos]) if Rq!=(0,0,0,1) and tuple(Rq)!=(0.0,0.0,0.0,1.0) else pos+np.array(P)
    for k in range(len(m["subs"])):
        F=raster(pos,[tris_sub(m,k)],[0])
        sob=[(key,F[key][0]-H[key][0]) for key in F if key in H]
        if not sob: continue
        dy=np.array([d for _,d in sob])
        print("%-28s sub%d %-40s área %6.0f m² sobre calçada %6.0f m²: |dy|<=5mm %6.0f  acima %6.0f  abaixo %6.0f"%(t["nome"],k,p.split("\\")[-1][:40],len(F)/16,len(sob)/16,(abs(dy)<=.005).sum()/16,(dy>.005).sum()/16,(dy<-.005).sum()/16))
        res[(t["nome"],k)]=sob
pickle.dump(res,open("sobre_%s.pkl"%re.sub(r"\W","_",sys.argv[1])[:30],"wb"))
