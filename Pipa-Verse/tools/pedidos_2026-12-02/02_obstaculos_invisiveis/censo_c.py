# Categoria C refinada: colisor ligado sem desenho nele/filhos. Sobe até o avô: se o pai (ou avô) desenha algo
# (MeshRenderer ligado em qualquer descendente ou prefab filho), é o padrão "colisor ao lado do desenho" (escada, frente de pedra).
# Sobra = C_SEM_DESENHO_NO_GRUPO (suspeito de parede invisível).
import sys, collections
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/10_colisao_fantasma/scripts")
import base
base.carregar(sys.argv[1]); from base import *
filhos = collections.defaultdict(list); pifilho = set()
for k, t in TR.items():
    pai = t["pai"] if not t["stripped"] else (PI.get(t["pi"]) or {}).get("pai")
    if pai and pai != "0":
        filhos[pai].append(k)
        if t["stripped"]: pifilho.add(pai)
for pi in PI.values():
    if pi["pai"] and pi["pai"] != "0": pifilho.add(pi["pai"])
memo = {}
def desenha(tid):
    if tid in memo: return memo[tid]
    t = TR[tid]; r = False
    if t["stripped"]: r = True
    else:
        g = GO.get(t["go"])
        if g and g["ativo"] == "0": r = False
        elif MR.get(t["go"]) == "1" or tid in pifilho: r = True
        else: r = any(desenha(f) for f in filhos.get(tid, []))
    memo[tid] = r; return r
N = {"64":"MeshCollider","65":"Box","136":"Capsule","135":"Sphere"}
out = []; cont = collections.Counter()
for c in COL:
    if c["en"] != "1" or c["trig"] == "1": continue
    tid = GO2TR.get(c["go"])
    if not tid or not ativo_hier(tid) or desenha(tid): continue
    if MR.get(c["go"]) == "0": cat = "B"
    else: cat = "C"
    pai = TR[tid]["pai"]; avo = TR[pai]["pai"] if pai in TR else None
    if pai in TR and desenha(pai): nivel = "pai desenha"
    elif avo in TR and desenha(avo): nivel = "avo desenha"
    else: nivel = "GRUPO SEM DESENHO"
    cont[(cat, nivel)] += 1
    p = mundo(tid)[0]
    extra = nome_malha(c.get("mesh")) if c["cls"] == "64" else (str(c.get("size")) if c["cls"] == "65" else "")
    out.append((cat, nivel, caminho(tid), N.get(c["cls"], c["cls"]), "x %.1f y %.1f z %.1f" % tuple(p), c["go"], extra))
print(dict(cont))
with open(sys.argv[2], "w", encoding="utf-8") as h:
    for r in sorted(out): h.write("\t".join(map(str, r)) + "\n")
