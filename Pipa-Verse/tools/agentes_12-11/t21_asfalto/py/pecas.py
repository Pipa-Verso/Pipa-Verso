# t21: pedaços conectados de uma submalha, com área, caixa e quanto cai em cima de asfalto (rua_y.npy)
import sys, os, numpy as np; sys.path.insert(0, os.path.dirname(__file__)); import malha_asset as MA
X0, Z0, P, NX, NZ = -300.0, -280.0, 0.5, 2800, 1900
rua = np.load(os.path.dirname(__file__) + "/../rua_y.npy")
pos, tris = MA.ler(sys.argv[1]); s = int(sys.argv[2]); tt = tris[s]
key = lambda i: (round(pos[i][0], 2), round(pos[i][1], 2), round(pos[i][2], 2))
par = {}
def f(a):
    while par.setdefault(a, a) != a: par[a] = par[par[a]]; a = par[a]
    return a
for a, b, c in tt:
    ka, kb, kc = key(a), key(b), key(c); par[f(kb)] = f(ka); par[f(kc)] = f(ka)
g = {}
for t in tt: g.setdefault(f(key(t[0])), []).append(t)
out = []
for k, ts in g.items():
    area = 0; xs = []; zs = []; ys = []; sobre = 0; amostras = 0
    for a, b, c in ts:
        A, B, C = np.array(pos[a]), np.array(pos[b]), np.array(pos[c]); area += np.linalg.norm(np.cross(B - A, C - A)) / 2
        for p_ in (A, B, C): xs.append(p_[0]); zs.append(p_[2]); ys.append(p_[1])
        for u, v in [(1/3, 1/3), (0.6, 0.2), (0.2, 0.6), (0.2, 0.2)]:
            q = A + u * (B - A) + v * (C - A); i = int((q[0] - X0) / P); j = int((q[2] - Z0) / P); amostras += 1
            if 0 <= i < NX and 0 <= j < NZ and not np.isnan(rua[j * NX + i]) and q[1] - rua[j * NX + i] > -0.02: sobre += 1
    out.append((area, min(xs), max(xs), min(zs), max(zs), min(ys), max(ys), len(ts), sobre / amostras))
out.sort(reverse=True)
for o in out[: int(sys.argv[3]) if len(sys.argv) > 3 else 40]: print("área %7.1f m² | x %.1f..%.1f z %.1f..%.1f y %.2f..%.2f | tri %d | sobre asfalto %.0f%%" % (*o[:8], o[8] * 100))
print("pedaços", len(out))
