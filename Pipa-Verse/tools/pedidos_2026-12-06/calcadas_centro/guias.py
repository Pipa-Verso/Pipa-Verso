# 06/12 — SÓ LEITURA: em toda a beira de asfalto do Centro que TEM calçada ao lado, existe a face da guia (parede vertical entre a
# pista y≈0,03 e o tampo y≈0,15)? Amostra a borda do asfalto a cada 0,5 m e procura parede (qualquer malha de chão) a ≤ 0,10 m.
# Uso: [USAR_NOVOS=1] python guias.py prefixo_cache
import sys, os, re, json, pickle, numpy as np
from shapely.geometry import Point
from shapely import prepared
from scipy.spatial import cKDTree
sys.stdout.reconfigure(encoding="utf-8")
AQUI = os.path.dirname(os.path.abspath(__file__)); pref = sys.argv[1]
os.environ["SO_SEGMENTOS"] = "1"; g = {"__name__": "x", "__file__": os.path.join(AQUI, "paredes.py")}
exec(open(os.path.join(AQUI, "paredes.py"), encoding="utf-8").read(), g); SEGS, YS, ARV = g["segs"], g["ys"], g["ARV"]
def tem_guia(x, z):   # parede que passa pela pista/tampo (y de ≤ 0,05 até ≥ 0,12) a ≤ 10 cm
    pt = Point(x, z)
    return any(SEGS[i].distance(pt) <= 0.10 and YS[i][0] <= 0.05 and YS[i][1] >= 0.12 for i in ARV.query(pt.buffer(0.10)))
G = pickle.load(open(os.path.join(AQUI, f"_cache_{pref}.pkl"), "rb")); ASF, CAL = G["ASF"], G["CAL"]; pC = prepared.prep(CAL); pA = prepared.prep(ASF)
X0, X1, Z0, Z1 = 198, 544, 200, 541
aneis = []
for p in (ASF.geoms if hasattr(ASF, "geoms") else [ASF]): aneis.append(p.exterior); aneis += list(p.interiors)
tot = 0; sem = []
for r in aneis:
    L = r.length; n = max(2, int(L / 0.5))
    for i in range(n):
        p = r.interpolate(i * L / n)
        if not (X0 <= p.x <= X1 and Z0 <= p.y <= Z1): continue
        q = r.interpolate(min(L, i * L / n + 0.05)); q0 = r.interpolate(max(0, i * L / n - 0.05)); tx, tz = q.x - q0.x, q.y - q0.y; ln = (tx*tx + tz*tz) ** .5
        if ln < 1e-9: continue
        nx, nz = tz / ln, -tx / ln
        if pA.contains(Point(p.x + nx * .3, p.y + nz * .3)): nx, nz = -nx, -nz
        if not pC.contains(Point(p.x + nx * .3, p.y + nz * .3)): continue     # só onde há calçada do lado
        if pC.contains(Point(p.x - nx * .05, p.y - nz * .05)): continue      # beira do asfalto POR BAIXO de calçada (não se vê): a guia é a da calçada
        tot += 1
        if not tem_guia(p.x, p.y): sem.append((round(p.x, 2), round(p.y, 2)))
print(f"{pref}: beira de asfalto com calçada {tot*0.5:.0f} m; SEM face de guia a ≤ 10 cm: {len(sem)*0.5:.1f} m")
json.dump(sem, open(os.path.join(AQUI, f"guias_{pref}.json"), "w"), indent=0)
