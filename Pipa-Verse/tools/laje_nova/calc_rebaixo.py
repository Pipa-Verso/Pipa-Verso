# Calcula (fora do Blender, com shapely) o patamar alto menos a faixa da rampa -> ln_rebaixo.json
import json, math
from shapely.geometry import Polygon, LineString
import ln_planta as P
def catmull(pts, passo=1.0):
    pts = [tuple(p) for p in pts]; ext = [tuple(2*a-b for a, b in zip(pts[0], pts[1]))] + pts + [tuple(2*a-b for a, b in zip(pts[-1], pts[-2]))]
    out = []
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i-1], ext[i], ext[i+1], ext[i+2]
        n = max(2, int(math.dist(p1, p2) / passo))
        for k in range(n):
            t = k / n
            out.append(tuple(0.5*((2*b) + (-a+c)*t + (2*a-5*b+4*c-d)*t*t + (-a+3*b-3*c+d)*t**3) for a, b, c, d in zip(p0, p1, p2, p3)))
    out.append(ext[-2]); return out
m = lambda p: ((p[0]-768)*0.15, (512-p[1])*0.15)
linha = catmull([m(p) for p in P.RAMPA], 0.5)
# só o trecho que já desce (depois do ponto 1): o trecho plano da boca fica no nível da rua
L = [0.0]
for i in range(1, len(linha)): L.append(L[-1] + math.dist(linha[i], linha[i-1]))
l1 = sum(math.dist(m(P.RAMPA[i]), m(P.RAMPA[i+1])) for i in range(1)) * 0.98
trecho = [p for p, l in zip(linha, L) if l >= l1 - 2.0]
faixa = LineString(trecho).buffer(P.RAMPA_LARG / 2 + 0.35, cap_style=2, join_style=1)
alto = Polygon([m(p) for p in P.NIVEL_ALTO])
res = alto.difference(faixa)
if res.geom_type != "Polygon": res = max(res.geoms, key=lambda g: g.area)
res = res.simplify(0.05)
cont = [(round(x, 3), round(y, 3)) for x, y in list(res.exterior.coords)[:-1]]
json.dump({"NIVEL_ALTO_REBAIXO_M": cont}, open("ln_rebaixo.json", "w"))
print("vértices", len(cont), "área tirada m²", round(alto.area - res.area, 1), "furos", len(res.interiors))
