# Acha as peças da linha de "dê a preferência" (0,40 x 0,50 m) numa malha de sinalização.
import sys, numpy as np
from shapely.geometry import MultiPoint
import malha_unity as MU
def pecas(m, tol=0.03):
    s = m["subs"][0]; tam = 2 if m["fmt"]==0 else 4
    idx = m["idx"][s["firstByte"]//tam: s["firstByte"]//tam + s["indexCount"]].reshape(-1,3)
    P = m["pos"]; out = []
    for k in MU.ilhas(P, idx):
        pts = P[np.unique(idx[k].ravel())][:, [0,2]]
        r = MultiPoint([tuple(p) for p in pts]).minimum_rotated_rectangle
        xs = list(r.exterior.coords)
        a = np.hypot(*np.subtract(xs[1], xs[0])); b = np.hypot(*np.subtract(xs[2], xs[1]))
        if abs(min(a,b)-0.40) < tol and abs(max(a,b)-0.50) < tol and abs(r.area - MultiPoint([tuple(p) for p in pts]).convex_hull.area) < 0.01:
            out.append((k, pts.mean(0)))
    return idx, out
if __name__ == "__main__":
    m = MU.ler(sys.argv[1]); idx, out = pecas(m)
    C = np.array([c for _, c in out]); print("pecas", len(out))
    if len(out):
        # grupos: ligação < 1,2 m
        g = list(range(len(C)))
        def a(i):
            while g[i]!=i: i=g[i]
            return i
        for i in range(len(C)):
            d = np.hypot(*(C - C[i]).T)
            for j in np.where(d < 1.2)[0]: g[a(j)] = a(i)
        grupos = {}
        for i in range(len(C)): grupos.setdefault(a(i), []).append(i)
        print("grupos", len(grupos), sorted(len(v) for v in grupos.values()))
        for v in list(grupos.values())[:60]: print(np.round(C[v].mean(0),1), len(v))
