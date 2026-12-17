# I07c — diagnóstico dos buracos do conferir_c (régua exata): que faces existem a até 2 mm do ponto, a que distância e com que ny
import os, sys, json, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
os.environ["I07C_RODADA"] = "9"
import gerar_c as C
from shapely.geometry import Polygon, Point
d = json.load(open(os.path.join(AQUI, "conferir_c.json"), encoding="utf-8"))
pts = [tuple(p) for p in d["ex_buraco"]]
p = C.Pisos(ny_min=0.0)
for x, z in pts:
    print((x, z))
    for j in p.indices((x - 0.01, z - 0.01, x + 0.01, z + 0.01)):
        t = p.T[j]; q = Polygon([(v[0], v[2]) for v in t])
        if q.area < 1e-14: continue
        dist = q.distance(Point(x, z))
        if dist < 2e-3:
            n = np.cross(t[1] - t[0], t[2] - t[0]); ny = abs(n[1]) / (np.linalg.norm(n) + 1e-15)
            print("   dist %.6f mm  ny %.3f  y %.4f  area %.2e" % (dist * 1000, ny, t[:, 1].mean(), q.area))
