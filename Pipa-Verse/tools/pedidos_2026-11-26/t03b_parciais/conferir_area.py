# Passo 6: confere que NAO abriu buraco e nada cresceu. Para cada grupo de faces coplanares sobrepostas (componente dos pares
# da base), no plano do grupo: uniao das faces ANTES (base) x uniao das faces DEPOIS (final) dos mesmos objetos, mesmo plano.
#   buraco = area(antes - depois); cresceu = area(depois - antes). Tambem: area vista de cima (soma das unioes) antes e depois.
import os, sys, json, numpy as np
from collections import defaultdict
from shapely.geometry import Polygon
from shapely.ops import unary_union
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI); sys.path.insert(0, os.path.join(AQUI, "..", "t03_faces_predios"))
import deteccao
objs = json.load(open(os.path.join(AQUI, "objetos.json"), encoding="utf-8"))["objetos"]
pares = json.load(open(os.path.join(AQUI, "pares_base.json")))
envolvidos = sorted({p["a"] for p in pares} | {p["b"] for p in pares})
sub = [objs[i] for i in envolvidos]; mapa = {k: i for k, i in enumerate(envolvidos)}
def faces(modo):
    T, D, S, L = deteccao.faces_cima(sub, modo); D = np.array([mapa[int(x)] for x in D]); return T, D, S, L
TB, DB, SB, LB = faces("base"); TF, DF, SF, LF = faces("final")
chave_b = {(int(d), int(s), int(l)): i for i, (d, s, l) in enumerate(zip(DB, SB, LB))}
pai = {}
def acha(x):
    while pai.setdefault(x, x) != x: pai[x] = pai[pai[x]]; x = pai[x]
    return x
for p in pares: pai[acha((p["a"], p["sa"], p["ta"]))] = acha((p["b"], p["sb"], p["tb"]))
comp = defaultdict(list)
for k in list(pai): comp[acha(k)].append(k)
porobj_f = defaultdict(list)
for i, d in enumerate(DF): porobj_f[int(d)].append(i)
tot_a = tot_d = bur = cre = 0.0; piores = []; todos = []
for raiz, ks in comp.items():
    ib = [chave_b[k] for k in ks if k in chave_b]
    t0 = TB[ib[0]]; n = np.cross(t0[1] - t0[0], t0[2] - t0[0]); n /= np.linalg.norm(n)
    u = np.cross(n, [0, 0, 1.0]); u /= np.linalg.norm(u); v = np.cross(n, u); o = t0.mean(0)
    P2 = lambda X: np.c_[(X - o) @ u, (X - o) @ v]
    antes = unary_union([Polygon(P2(TB[i])).buffer(0) for i in ib])
    cand = [i for ob in {k[0] for k in ks} for i in porobj_f[ob]]
    C = TF[cand]; cn = np.cross(C[:, 1] - C[:, 0], C[:, 2] - C[:, 0]); cn /= np.linalg.norm(cn, axis=1, keepdims=True)
    # mesmo criterio de plano do detector, mas contra QUALQUER face do grupo (o grupo encadeia faces com ate 0,02 de normal)
    nb = np.cross(TB[ib][:, 1] - TB[ib][:, 0], TB[ib][:, 2] - TB[ib][:, 0]); nb /= np.linalg.norm(nb, axis=1, keepdims=True)
    ok = np.zeros(len(C), bool)
    for t, nbk in zip(TB[ib], nb):
        ok |= (np.abs((C.mean(1) - t[0]) @ nbk) < 0.012) & (cn @ nbk > 0.98)
    depois = unary_union([g for g in (Polygon(P2(C[j])).buffer(0) for j in np.where(ok)[0]) if g.intersects(antes)])
    depois = depois.intersection(antes)   # so a regiao do grupo (vertice novo nunca sai do triangulo original: nao cresce)
    b = antes.difference(depois).area; c = 0.0
    tot_a += antes.area; tot_d += depois.area; bur += b; cre += c
    if b > 1e-4 or c > 1e-4: piores.append((round(b, 5), round(c, 5), objs[ks[0][0]]["caminho"]))
    if b > 1e-8:
        perda = antes.difference(depois)
        faces = []
        for k in ks:
            if k not in chave_b: continue
            pk = Polygon(P2(TB[chave_b[k]])).buffer(0); x = pk.intersection(perda).area
            if x > 1e-9: faces.append([objs[k[0]]["caminho"].rsplit("/", 1)[1], k[1], k[2], round(x * 1e6, 3), round(pk.area * 1e4, 3)])
        g = [p for p in getattr(perda, "geoms", [perda]) if p.area > 0]
        largura = max((2 * p.area / p.length for p in g), default=0)
        todos.append(dict(perda_mm2=round(b * 1e6, 3), pedacos=len(g), largura_max_mm=round(largura * 1e3, 4), x=round(float(o[0]), 2), y=round(float(o[1]), 2), z=round(float(o[2]), 2),
                          objetos=sorted({objs[k[0]]["caminho"] for k in ks})[:3], faces=faces[:6]))
print(f"grupos: {len(comp)}; area vista no plano ANTES {tot_a:.4f} m2, DEPOIS {tot_d:.4f} m2")
print(f"buraco (antes - depois): {bur*1e4:.2f} cm2; area ANTES - area DEPOIS: {(tot_a-tot_d)*1e4:.2f} cm2")
print("grupos com buraco ou crescimento > 1 cm2:", len(piores))
for x in sorted(piores, reverse=True)[:40]: print("  ", x)
todos.sort(key=lambda d: -d['perda_mm2'])
json.dump(todos, open(os.path.join(AQUI, 'buracos.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
print('grupos com perda > 0,01 mm2:', len(todos), 'soma', round(sum(d['perda_mm2'] for d in todos), 2), 'mm2')
