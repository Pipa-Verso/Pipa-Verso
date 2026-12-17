import pickle, numpy as np
from shapely.geometry import MultiPoint
from mundo import *
import malha_unity as MU
res = pickle.load(open("grandes.pkl","rb"))
tid, go, g, p, hit = [r for r in res if "Preenchimento_frestas" in r[3]][0]
print(caminho(tid), p, mundo(tid), MR[go])
m = MU.ler(p); P = m["pos"]; tam = 2 if m["fmt"]==0 else 4
for si in range(len(m["subs"])):
    s = m["subs"][si]
    idx = m["idx"][s["firstByte"]//tam: s["firstByte"]//tam + s["indexCount"]].reshape(-1,3) + s["baseVertex"]
    if si != 9: print("sub", si, len(idx)); continue
    isl = MU.ilhas(P, idx); print("sub9 tris", len(idx), "ilhas", len(isl))
    for k in isl:
        V = P[np.unique(idx[k].ravel())]
        c = V.mean(0); h = MultiPoint([tuple(v) for v in V[:, [0,2]]])
        r = h.minimum_rotated_rectangle; xs = list(r.exterior.coords)
        a = np.hypot(*np.subtract(xs[1], xs[0])); b = np.hypot(*np.subtract(xs[2], xs[1]))
        print("  ilha tris=%d c=(%.1f,%.2f,%.1f) ret=%.2fx%.2f y=%.3f..%.3f area=%.2f" % (len(k), *c, min(a,b), max(a,b), V[:,1].min(), V[:,1].max(), h.convex_hull.area))
