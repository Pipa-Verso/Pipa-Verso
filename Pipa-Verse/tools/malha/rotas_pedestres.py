# Rotas dos moradores que andam (07/10/2026, Eduardo #12: "coisas coerentes com a cena, não vagar aleatoriamente"). Antes cada
# morador extra ia e voltava entre 2 pontos da mesma calçada. Agora: volta no quarteirão pela calçada — o anel externo de cada
# faixa de calçada (lado da guia) recuado 1,3 m para dentro, simplificado e com pontos a cada ~4 m. Ninguém atravessa a rua.
# Saída: PipaVerse-Unity63/Assets/PipaVerse/Resources/Pedestres/rotas_calcada.json  [{"p": [[x, z], ...], "L": metros}]
import json, os, math
from shapely.geometry import Polygon, LineString
from shapely.ops import unary_union
import numpy as np
PASTA = os.path.dirname(os.path.abspath(__file__))
M = json.load(open(os.path.join(PASTA, "malha.json")))
def topo(nome):
    m = M.get(nome)
    if not m or not m["t"]: return []
    V = np.array(m["v"]); T = np.array(m["t"]); P = V[T]
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ok = np.abs(n[:, 2]) > 0.5 * (np.linalg.norm(n, axis=1) + 1e-12)
    return [Polygon(t[:, :2]) for t in P[ok] if Polygon(t[:, :2]).area > 1e-6]
calc = unary_union([p.buffer(0.03) for p in topo("Calcadas")]).buffer(-0.03)
rotas = []
for g in getattr(calc, "geoms", [calc]):
    if g.area < 150: continue
    miolo = g.buffer(-1.3, join_style="round")
    for h in getattr(miolo, "geoms", [miolo]):
        if h.is_empty or h.geom_type != "Polygon": continue
        anel = LineString(h.exterior.coords).simplify(0.6)
        L = anel.length
        if L < 60: continue                                   # pedaço curto (canto solto): não vira volta
        n = max(8, int(L / 4.0))
        pts = [anel.interpolate(i * L / n) for i in range(n)]
        rotas.append({"p": [[round(q.x, 2), round(q.y, 2)] for q in pts], "L": round(L, 1)})
OUT = os.path.join(PASTA, "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "Pedestres")
os.makedirs(OUT, exist_ok=True)
json.dump(rotas, open(os.path.join(OUT, "rotas_calcada.json"), "w"))
print(f"voltas de quarteirão: {len(rotas)}, comprimento médio {np.mean([r['L'] for r in rotas]):.0f} m, total {sum(r['L'] for r in rotas) / 1000:.1f} km")
