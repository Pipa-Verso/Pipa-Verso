# Costura entre a calçada da MalhaViaria (Calcadas_t18, y 0,16) e a Calcada_externa do Bairro_Parque (y 0,15) no anel do Parque:
# ao longo do anel, mede a fresta/sobreposição (m) e o degrau (m) entre as duas faces de cima, a cada 0,5 m.
import numpy as np, pickle, sys
from perfil import carregar, em
lados={"S":("z",236.0,238.0,640,930),"N":("z",470.0,472.5,640,930),"O":("x",610.5,613.0,262,446),"L":("x",943.0,945.5,262,446)}
out={}
for nome,(eixo,a0,a1,b0,b1) in lados.items():
    caixa=(b0,b1,a0,a1) if eixo=="z" else (a0,a1,b0,b1)
    D=carregar(caixa)
    res=[]
    for b in np.arange(b0,b1,0.5):
        topo=[]
        for a in np.arange(a0,a1,0.01):
            x,z=(b,a) if eixo=="z" else (a,b)
            r=[h for h in em(D,x,z) if h[1] in ("Calcadas","Calcada_externa","Preench","Piso_quarteiroes")]
            topo.append((a,r[0] if r else None, r))
        # trocas de dono ao longo do corte
        dono=[t[1][1] if t[1] else "VAZIO" for t in topo]
        tr=[(topo[i][0],dono[i-1],dono[i]) for i in range(1,len(dono)) if dono[i]!=dono[i-1]]
        vaz=sum(1 for d in dono if d=="VAZIO")*0.01
        dup=sum(1 for t in topo if len([h for h in t[2] if h[1] in ("Calcadas","Calcada_externa")])>1 and abs(t[2][0][0]-t[2][1][0])<0.02)*0.01
        res.append((b,tr,vaz,dup))
    out[nome]=res
    vz=np.array([r[2] for r in res]); du=np.array([r[3] for r in res])
    print(nome,"cortes",len(res),"fresta (m) média %.3f máx %.3f  com fresta: %d  | sobreposição Calcadas×externa média %.3f máx %.3f"%(vz.mean(),vz.max(),(vz>0).sum(),du.mean(),du.max()))
    for r in res[:3]: print("   ",r[0],r[1])
pickle.dump(out,open("costura_parque.pkl","wb"))
