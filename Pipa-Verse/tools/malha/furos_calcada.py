# Furos no TAMPO da calçada (08/10, Eduardo #2: "calçada quebrada", cunhas escuras): união exata dos triângulos de cima de
# cada malha de calçada; furos internos (anéis) e entalhes finos da borda = triângulos que faltam. Lista posição e área.
import json, numpy as np, sys
from shapely.geometry import Polygon
from shapely.ops import unary_union
M = json.load(open("malha.json"))
def tops(nome):
    m = M[nome]; V = np.array(m["v"]); T = np.array(m["t"]); P = V[T]
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); L = np.linalg.norm(n, axis=1) + 1e-12
    ok = n[:, 2] / L > 0.5
    return [Polygon(t[:, :2]) for t in P[ok] if Polygon(t[:, :2]).area > 1e-9]
res = []
for nome in [k for k in M if k.startswith("Calcada")]:
    U = unary_union([p.buffer(0.0005) for p in tops(nome)]).buffer(-0.0005)
    for g in getattr(U, "geoms", [U]):
        for r in g.interiors:
            h = Polygon(r)
            if h.area > 0.002: res.append((round(h.area, 3), nome, [round(c, 1) for c in h.centroid.coords[0]], "furo"))
    # entalhe: diferença entre a casca convexa local e... usa fechamento morfológico de 0,3 m
    F = U.buffer(0.15, join_style="mitre").buffer(-0.15, join_style="mitre")
    D = F.difference(U)
    for g in getattr(D, "geoms", [D]):
        if g.area > 0.01: res.append((round(g.area, 3), nome, [round(c, 1) for c in g.centroid.coords[0]], "entalhe"))
res = [r for r in res if r[0] < 30]; res.sort(reverse=True)
print(len(res), "falhas; área total %.2f m²" % sum(r[0] for r in res))
for r in res[:40]: print(r)
