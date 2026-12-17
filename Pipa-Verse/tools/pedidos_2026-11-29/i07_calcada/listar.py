# lista objetos com malha de chão/calçada na ReeloCity: caminho, ativo, malha, materiais, caixa no mundo (x,z)
import pickle, os, sys, numpy as np, re
from mundo import *
mapa = pickle.load(open("guids.pkl","rb")); AB = pickle.load(open("aabb.pkl","rb"))
go2tr = {t["go"]: k for k, t in TR.items() if not t["stripped"]}
filtro = re.compile(sys.argv[1] if len(sys.argv)>1 else "Calcad|calcad|fresta|Chao|Piso|Areia|Orla")
def ativo(tid):
    while tid and tid!="0" and tid in TR:
        t=TR[tid]
        if t["stripped"]: tid=PI.get(t["pi"],{}).get("pai"); continue
        if GO.get(t["go"],{}).get("ativo")=="0": return False
        tid=t["pai"]
    return True
for go,(fid,g) in MF.items():
    p = mapa.get(g,"?"); nome = GO.get(go,{}).get("nome","?")
    if not (filtro.search(p) or filtro.search(nome)): continue
    tid = go2tr.get(go); 
    if tid is None: continue
    P,Rr,S = mundo(tid)
    bb=""
    if g in AB:
        c,e = AB[g]; cs=[np.array(P)+qrot(Rr,np.array(S)*(c+e*np.array(s))) for s in [(a,b,d) for a in(-1,1) for b in(-1,1) for d in(-1,1)]]
        cs=np.array(cs); bb="x[%.0f,%.0f] y[%.2f,%.2f] z[%.0f,%.0f]"%(cs[:,0].min(),cs[:,0].max(),cs[:,1].min(),cs[:,1].max(),cs[:,2].min(),cs[:,2].max())
    print(("A" if ativo(tid) else "-"), caminho(tid), "|", os.path.basename(p), fid, "|", bb)
