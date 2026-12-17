import pickle, re, numpy as np, os
AQUI = os.path.dirname(os.path.abspath(__file__))
C = pickle.load(open(os.path.join(AQUI, "cena.pkl"), "rb")); gos, trs, pis = C["gos"], C["trs"], C["pis"]
g2t = {v[0]: k for k, v in trs.items()}; cache = {}
def mundo(ti):
    if ti in cache: return cache[ti]
    g, fa, M = trs[ti]; W = M if fa not in trs else mundo(fa) @ M; cache[ti] = W; return W
def caminho(ti):
    n = []
    while ti in trs: n.append(gos.get(trs[ti][0], ("?",))[0]); ti = trs[ti][1]
    return "/".join(n[::-1])
def ativo(ti):
    while ti in trs:
        if not gos.get(trs[ti][0], ("", True))[1]: return False
        ti = trs[ti][1]
    return True
