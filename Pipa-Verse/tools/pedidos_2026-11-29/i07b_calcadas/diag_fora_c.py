# I07c — buraco_fora do conferir_b: o que havia no estado b (Preenchimento) e o que o piso novo/Preenchimento do c tem perto
import os, sys, json, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
os.environ["I07C_RODADA"] = "1"
import gerar_c as C
from analisar import tris_sub
from shapely.geometry import Polygon, Point
pts = [tuple(map(float, a.split(","))) for a in sys.argv[1:]]
rel = json.load(open(os.path.join(AQUI, "novos_c", "relatorio_c.json"), encoding="utf-8"))
def tris(path):
    m = C.ler(path); P = m["pos"].astype(np.float64); out = []
    for k in range(len(m["subs"])):
        for i, t in enumerate(tris_sub(m, k)): out.append((k, i, P[t]))
    return out
for nome, a, b in (("PREENCH b", C.depois_b(C.RP_PRE), None), ("PREENCH c", os.path.join(AQUI, "novos_c", rel["arquivos"][C.RP_PRE]["novo"]), None),
                   ("CALCADAS c", os.path.join(AQUI, "novos_c", rel["arquivos"][C.RP_CAL]["novo"]), None)):
    T = tris(a)
    for x, z in pts:
        for k, i, p in T:
            if p[:, 0].min() > x + 0.3 or p[:, 0].max() < x - 0.3 or p[:, 2].min() > z + 0.3 or p[:, 2].max() < z - 0.3: continue
            q = Polygon([(v[0], v[2]) for v in p])
            if q.area < 1e-12: continue
            d = q.distance(Point(x, z))
            if d < 0.15:
                n = np.cross(p[1] - p[0], p[2] - p[0]); ny = n[1] / (np.linalg.norm(n) + 1e-15)
                print(nome, (x, z), "sub", k, "tri", i, "dist %.4f" % d, "ny %.2f" % ny, "y %.3f" % p[:, 1].mean(), "area %.4f" % q.area, "mat", C.PRE_MAT[k] if "PREENCH" in nome else "")
