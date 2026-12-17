# Calçadas exatas (shapely): união das faixas de calçada menos a união do asfalto; recortada em células de 8 m.
import json, math
from shapely.geometry import LineString, Polygon, MultiPolygon, box
from shapely.ops import unary_union
L = json.load(open("linhas.json"))
def linha2d(v, ext_ini=0.0):
    p = [tuple(q[:2]) for q in v["pts"]]
    if ext_ini:
        dx, dy = p[0][0] - p[1][0], p[0][1] - p[1][1]; n = math.hypot(dx, dy)
        p = [(p[0][0] + dx / n * ext_ini, p[0][1] + dy / n * ext_ini)] + p
    return LineString(p)
asf = unary_union([linha2d(v).buffer(v["larg"] / 2, cap_style=2, join_style=1) for v in L.values()])
cal = unary_union([linha2d(v, v["calc"] if "ini" in v["pontas"] else 0).buffer(v["larg"] / 2 + v["calc"], cap_style=2, join_style=1)
                   for v in L.values() if v["calc"] > 0])
cal = cal.difference(asf).buffer(0)
polys = list(cal.geoms) if isinstance(cal, MultiPolygon) else [cal]
polys = [p for p in polys if p.area > 0.5]
def aneis(p):
    p = p.segmentize(1.0)
    ps = list(p.geoms) if hasattr(p, "geoms") else [p]
    out = []
    for q in ps:
        if q.geom_type != "Polygon": continue
        out += [list(q.exterior.coords)[:-1]] + [list(i.coords)[:-1] for i in q.interiors]
    return out
bordas = [a for p in polys for a in aneis(p)]
x0, y0, x1, y1 = cal.bounds; cel = []
x = math.floor(x0 / 8) * 8
while x < x1:
    y = math.floor(y0 / 8) * 8
    while y < y1:
        g = cal.intersection(box(x, y, x + 8, y + 8))
        for q in (g.geoms if hasattr(g, "geoms") else [g]):
            if q.geom_type == "Polygon" and q.area > 0.01:
                a = aneis(q)
                if a: cel.append(a)
        y += 8
    x += 8
json.dump({"bordas": bordas, "celulas": cel}, open("calcadas.json", "w"))
print("calçada m²", round(cal.area), "peças", len(polys), "células", len(cel), "bordas", len(bordas))
