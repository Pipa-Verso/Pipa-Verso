import re, collections
from base02 import *
c=collections.Counter()
ex={}
for ti,(g,fa,p,r,s) in trs.items():
    n=nome_go(ti)
    if re.match(r"^(Poste_rua_|Poste_praca_)",n) and g in mf and ativo(ti):
        k=(n.split("_")[1], mf[g]); c[k]+=1; ex.setdefault(k,(n,s,caminho(ti)))
for k,v in c.most_common(): print(v,k,ex[k])
