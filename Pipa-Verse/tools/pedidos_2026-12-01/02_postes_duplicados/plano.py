# L02: simula o plano "UM circuito só = rede RE" no grafo de HOJE (sem mexer em nada):
#  - apaga a rede antiga da Laje Nova inteira (47 postes LN + fios LN + vãos I08b/I08c que tocam LN);
#  - apaga postes I08c colados (< 5 m) num poste existente e religa o vão direto;
#  - lista postes RE que ficariam sem fio e ilhas (componentes) da rede.
import json, re, collections, numpy as np
from scipy.spatial import cKDTree
from shapely.geometry import LineString, Point
from shapely.strtree import STRtree
P = json.load(open("postes.json", encoding="utf-8")); PN = {p["nome"]: p for p in P}
V = [tuple(v) for v in json.load(open("vaos_hoje.json"))]
out = open("plano.txt", "w", encoding="utf-8")
def w(*a): print(*a); print(*a, file=out)
def comp(vaos, nos):
    pai = {n: n for n in nos}
    def f(x):
        while pai[x] != x: pai[x] = pai[pai[x]]; x = pai[x]
        return x
    for a, b, _ in vaos:
        if a in pai and b in pai: pai[f(a)] = f(b)
    g = collections.defaultdict(list)
    for n in nos: g[f(n)].append(n)
    return sorted(g.values(), key=len, reverse=True)
def grau(vaos):
    c = collections.Counter()
    for a, b, _ in vaos: c[a] += 1; c[b] += 1
    return c
ENE = [p["nome"] for p in P if p["classe"] in ("RE", "RE_I08c", "LN_antiga", "LN_I08c")]
g0 = grau(V); cs = comp(V, ENE)
w(f"HOJE: postes de energia RE+LN {len(ENE)}; vãos {len(V)}; sem fio {sum(1 for n in ENE if g0[n]==0)}; ilhas {len(cs)} (maiores {[len(c) for c in cs[:6]]})")
# ---- passo 1: rede antiga da Laje Nova inteira
LN = {n for n in ENE if n.startswith("PosteEnergia_LN")}
V1 = [v for v in V if v[0] not in LN and v[1] not in LN]
w(f"\nPASSO 1 (apagar rede antiga LN): postes -{len(LN)}, vãos -{len(V)-len(V1)} ({collections.Counter(v[2] for v in V if v not in V1)})")
# ---- passo 2: postes I08c colados em poste existente (< 5 m)
XY = np.array([[PN[n]["x"], PN[n]["z"]] for n in ENE if n not in LN]); NOM = [n for n in ENE if n not in LN]; kd = cKDTree(XY)
cola = {}
for n in NOM:
    if PN[n]["classe"] != "RE_I08c": continue
    for j in kd.query_ball_point([PN[n]["x"], PN[n]["z"]], 5.0):
        if NOM[j] != n and PN[NOM[j]]["classe"] == "RE": cola[n] = NOM[j]
w(f"\nPASSO 2 (I08c colado < 5 m num poste RE que já existia): {cola}")
V2 = []
for a, b, r in V1:
    a2, b2 = cola.get(a, a), cola.get(b, b)
    if a2 != b2: V2.append((a2, b2, r + ("_religado" if (a2, b2) != (a, b) else "")))
for a, b, r in V2:
    if r.endswith("_religado"):
        L = np.hypot(PN[a]["x"] - PN[b]["x"], PN[a]["z"] - PN[b]["z"]); w(f"   vão religado {a} - {b}: L {L:.1f} m")
NOS2 = [n for n in NOM if n not in cola]
g2 = grau(V2); sem = [n for n in NOS2 if g2[n] == 0]; cs2 = comp(V2, NOS2)
w(f"\nDEPOIS: postes de energia {len(NOS2)}; vãos {len(V2)}; SEM FIO {len(sem)}: {sem}")
w(f"ilhas {len(cs2)}: tamanhos {[len(c) for c in cs2[:12]]}")
for c in cs2[1:]:
    if len(c) < 40: w("   ilha:", sorted(c))
# postes de energia RE a < 5 m entre si (depois)
XY2 = np.array([[PN[n]["x"], PN[n]["z"]] for n in NOS2]); k2 = cKDTree(XY2)
w("\nRE x RE a < 5 m (depois):", [(NOS2[a], NOS2[b], round(float(np.linalg.norm(XY2[a]-XY2[b])), 1)) for a, b in k2.query_pairs(5.0)])
# postes de luz na mesma calçada de um fio RE (a < 2,5 m da linha do fio) e a < 12 m de um poste RE
REL = [LineString([(PN[a]["x"], PN[a]["z"]), (PN[b]["x"], PN[b]["z"])]) for a, b, _ in V2]; TR = STRtree(REL)
w("\nPOSTES DE LUZ na mesma calçada da rede RE (< 2,5 m do fio) — fileira dupla:")
n_ = 0; por = collections.Counter()
for p in P:
    if p["classe"] != "luz": continue
    q = Point(p["x"], p["z"]); d = min((REL[i].distance(q) for i in TR.query(q.buffer(6))), default=99)
    dp = k2.query([p["x"], p["z"]])[0]
    if d < 2.5:
        n_ += 1; por[p["caminho"].split("/")[1]] += 1
        w(f"   {p['nome']:24s} ({p['x']:7.1f}; {p['z']:7.1f}) fio RE a {d:3.1f} m, poste RE a {dp:4.1f} m  {p['caminho']}")
w(f"   => {n_} postes de luz na linha da rede RE: {dict(por)}")
json.dump(dict(apagar_LN=sorted(LN), apagar_I08c_colado=cola, vaos_depois=V2), open("plano.json", "w", encoding="utf-8"), indent=0)
out.close()
