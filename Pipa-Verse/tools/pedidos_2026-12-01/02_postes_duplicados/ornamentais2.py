# L02: postes ornamentais da Laje Nova x rede RE que fica (depois de apagar a LN): colado (< 5 m de poste RE) / na linha do fio RE (< 4 m) / sozinho
import json, numpy as np
from scipy.spatial import cKDTree
from shapely.geometry import LineString, Point
P = {p["nome"]: p for p in json.load(open("postes.json", encoding="utf-8"))}
PL = json.load(open("plano.json", encoding="utf-8")); V = PL["vaos_depois"]
col = json.load(open("ornamentais.json"))
RE = [n for n in P if P[n]["classe"].startswith("RE") and n not in PL["apagar_I08c_colado"]]
k = cKDTree([[P[n]["x"], P[n]["z"]] for n in RE])
L = [LineString([(P[a]["x"], P[a]["z"]), (P[b]["x"], P[b]["z"])]) for a, b, _ in V]
out = open("ornamentais2.txt", "w", encoding="utf-8"); c = {"colado": [], "linha": [], "sozinho": []}
for x, z, y0, y1 in col:
    d, j = k.query([x, z]); q = Point(x, z); df = min(l.distance(q) for l in L)
    t = "colado" if d < 5 else ("linha" if df < 4 else "sozinho"); c[t].append((x, z))
    print(f"({x:7.1f}; {z:6.1f}) altura {y1-y0:4.1f} m  poste RE {RE[j]} a {d:4.1f} m, fio RE a {df:4.1f} m -> {t}", file=out)
print({k_: len(v) for k_, v in c.items()}, file=out); out.close(); print(open("ornamentais2.txt", encoding="utf-8").read()[-400:])
