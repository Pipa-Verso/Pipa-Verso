import sys, numpy as np, collections
from shapely.geometry import MultiPoint
import malha_unity as MU
m = MU.ler(sys.argv[1])
s = m["subs"][0]; tam = 2 if m["fmt"]==0 else 4
idx = m["idx"][s["firstByte"]//tam: s["firstByte"]//tam + s["indexCount"]].reshape(-1,3)
P = m["pos"]
isl = MU.ilhas(P, idx)
print("tris", len(idx), "ilhas", len(isl))
c = collections.Counter()
for k in isl:
    pts = P[np.unique(idx[k].ravel())][:, [0,2]]
    r = MultiPoint([tuple(p) for p in pts]).minimum_rotated_rectangle
    xs = list(r.exterior.coords)
    a = np.hypot(*np.subtract(xs[1], xs[0])); b = np.hypot(*np.subtract(xs[2], xs[1]))
    c[(round(min(a,b),2), round(max(a,b),2), len(k))] += 1
for k, v in sorted(c.items(), key=lambda kv: -kv[1])[:40]: print(k, v)
