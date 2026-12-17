import re, collections, subprocess
from base02 import *
G={"e51ad9e2494729a47b9e42800fddd042":"Cenario/ReeloCity/Malhas/Contorno_urbano.asset","e8e658cf24062374bbd932a30a38755c":"Cenario/ReeloCity/Malhas/Mobiliario.asset"}
c=collections.Counter(); ex={}
for ti,(g,fa,p,r,s) in trs.items():
    n=nome_go(ti)
    if not re.match(r"^(Poste|PosteEnergia|OF_poste|Praca_redonda_poste)",n) or re.search(r"_colisor$",n): continue
    if not ativo(ti): continue
    cam=caminho(ti)
    if "Barbearia" in cam or "Interiores" in cam or "RE_Postes" in cam: continue
    ms=[]
    for tj,(g2,fa2,*_) in trs.items():
        if (tj==ti or fa2==ti) and g2 in mf: ms.append(mf[g2])
    k=(re.sub(r"/[^/]*$","",cam), tuple(sorted(set(ms))))
    c[k]+=1; ex.setdefault(k,[]).append(n)
for k,v in c.most_common(): print(v,k[0],k[1],ex[k][:5])
