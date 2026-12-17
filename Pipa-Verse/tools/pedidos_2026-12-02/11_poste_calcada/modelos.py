import re, collections, glob, os
from base02 import *
# guid -> asset path
gp={}
for f in glob.glob(U+"Assets/**/*.meta", recursive=True):
    pass
grp=collections.defaultdict(list)
for ti in trs:
    n=nome_go(ti)
    if not re.match(r"^(Poste_rua_|Poste_praca_|Poste_\d|PosteEnergia|Poste_[A-Z])", n): continue
    if not ativo(ti): continue
    c=caminho(ti)
    # meshes of self and children
    ms=[]
    for tj,(g,fa,p,r,s) in trs.items():
        if fa==ti or tj==ti:
            if g in mf: ms.append((nome_go(tj), mf[g][1], mf[g][0]))
    key=(re.sub(r"/[^/]*$","",c), tuple(sorted(set(m[1] or m[2] for m in ms))))
    grp[key].append(n)
for (c,m),ns in sorted(grp.items()):
    print(len(ns), c, m, ns[:6])
