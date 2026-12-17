# Auditoria da malha viária gerada (malha.json): buracos/frestas entre superfícies e degraus na calçada/asfalto.
import json, numpy as np, math
from shapely.geometry import Polygon, box
from shapely.ops import unary_union
J = json.load(open("malha.json"))
def topo(nome):
    m = J.get(nome); 
    if not m or not m["t"]: return []
    V = np.array(m["v"]); T = np.array(m["t"]); P = V[T]
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ok = np.abs(n[:, 2]) > 0.5 * (np.linalg.norm(n, axis=1) + 1e-12)
    return P[ok]
sup = {}
for n in J:
    if n.startswith("_") or n in ("Predios_novos",) or n.startswith("Sinaliz"): continue
    sup[n] = topo(n)
uni = unary_union([Polygon(t[:, :2]).buffer(0.001) for n, ts in sup.items() for t in ts if Polygon(t[:, :2]).area > 1e-6])
BN = J["_bairros_novos"]; bairros = unary_union([box(b[0], b[2], b[1], b[3]) for b in BN.values()])
tudo = uni.union(bairros)
fech = tudo.buffer(0.6, join_style="mitre").buffer(-0.6, join_style="mitre")
gaps = fech.difference(tudo)
gs = [g for g in (gaps.geoms if hasattr(gaps, "geoms") else [gaps]) if g.area > 0.02]
print("frestas/buracos:", len(gs), "área %.1f m²" % sum(g.area for g in gs))
for g in sorted(gs, key=lambda g: -g.area)[:15]: print("  ", round(g.area, 2), [round(c, 1) for c in g.centroid.coords[0]])
# buracos internos (anéis) da superfície que não são prédio
ints = []
for p in (uni.geoms if hasattr(uni, "geoms") else [uni]):
    for r in p.interiors:
        h = Polygon(r)
        if h.area < 400 and not bairros.contains(h.centroid): ints.append(h)
print("anéis internos fora dos bairros:", len(ints), [ (round(h.area,1), [round(c,1) for c in h.centroid.coords[0]]) for h in ints[:12]])
# degraus: rasteriza a altura do topo da calçada/asfalto (0,5 m) e procura vizinhos com diferença 4–60 cm fora das guias
from PIL import Image, ImageDraw
X0, Y0, S = -280, -200, 0.5; NX, NY = int(1360 / S), int(840 / S)
alt = np.full((NY, NX), np.nan, np.float32); qual = np.zeros((NY, NX), np.int16)
nomes = list(sup.keys())
for k, n in enumerate(nomes):
    ts = sup[n]
    if not len(ts): continue
    img = Image.new("F", (NX, NY), float("nan")); d = ImageDraw.Draw(img)
    for t in ts:
        d.polygon([((x - X0) / S, (y - Y0) / S) for x, y, z in t], fill=float(t[:, 2].mean()))
    a = np.array(img); m = ~np.isnan(a)
    sel = m & (np.isnan(alt) | (a > alt)); alt[sel] = a[sel]; qual[sel] = k
dy = np.abs(np.diff(alt, axis=0)); dx = np.abs(np.diff(alt, axis=1))
mesmo_y = qual[1:, :] == qual[:-1, :]; mesmo_x = qual[:, 1:] == qual[:, :-1]
# degrau = salto bem maior que a inclinação em volta (rampa lisa não conta)
from scipy import ndimage
dyf = np.where(mesmo_y, dy, 0); dxf = np.where(mesmo_x, dx, 0)
my = ndimage.median_filter(np.nan_to_num(dyf), size=5); mx = ndimage.median_filter(np.nan_to_num(dxf), size=5)
deg = np.zeros_like(alt, bool)
deg[1:, :] |= (dyf > 0.03) & (dyf < 0.6) & (dyf > 3 * my + 0.01); deg[:, 1:] |= (dxf > 0.03) & (dxf < 0.6) & (dxf > 3 * mx + 0.01)
ys, xs = np.nonzero(deg)
print("degraus dentro da MESMA superfície (>4 cm):", len(ys))
from collections import Counter
c = Counter((nomes[qual[y, x]], int((X0 + x * S) // 20 * 20), int((Y0 + y * S) // 20 * 20)) for y, x in zip(ys, xs))
for (n, x, y), q in c.most_common(20): print("  ", n, x, y, q)
json.dump({"gaps": [[round(c, 1) for c in g.centroid.coords[0]] for g in gs], "degraus": [[k[1], k[2], k[0], q] for k, q in c.most_common(200)]}, open("unity/auditoria_calcadas.json", "w"))
