"""Item 04: diagnóstico — agrupa os triângulos de cima da submalha 0 pelo mapeamento UV (jacobiano du/dx,du/dz,dv/dx,dv/dz)
e pela tangente, com área de cada grupo. Mostra se a mesma malha tem pedaços com UV/tangente diferentes."""
import re, sys, numpy as np, collections
path = sys.argv[1]
d = open(path, encoding='utf-8').read(); vd = d[d.find('m_VertexData:'):]
n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
arr = np.frombuffer(data[:n * 48], np.uint8).reshape(n, 48)
P = arr[:, 0:12].copy().view('<f4').reshape(n, 3).astype(float); TG = arr[:, 24:40].copy().view('<f4').reshape(n, 4)
UV = arr[:, 40:48].copy().view('<f4').reshape(n, 2).astype(float)
subs = [(int(a), int(b), int(c)) for a, b, c in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: \d+\s+baseVertex: (\d+)', d)]
fmt32 = re.search(r'm_IndexFormat: (\d)', d).group(1) == '1'
idx = np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', d).group(1)), '<u4' if fmt32 else '<u2').astype(int)
fb, ic, bv = subs[0]; T = (idx[fb // (4 if fmt32 else 2):][:ic] + bv).reshape(-1, 3)
G = collections.defaultdict(float); ex = {}
for t in T:
    a, b, c = P[t]; e1, e2 = b - a, c - a
    A = abs(np.cross(e1, e2)[1]) / 2
    if A < 1e-6: continue
    M = np.array([[e1[0], e1[2]], [e2[0], e2[2]]]); du = UV[t[1]] - UV[t[0]], UV[t[2]] - UV[t[0]]
    J = np.linalg.solve(M, np.array(du))   # linhas: d/dx, d/dz ; colunas u, v
    tg = TG[t[0]]
    k = (tuple(np.round(J.ravel(), 2)), tuple(np.round(tg[[0, 2]], 1)), round(float(tg[3])))
    G[k] += A; ex.setdefault(k, (a[0], a[2]))
for k, A in sorted(G.items(), key=lambda x: -x[1])[:12]:
    print('%8.0f m2 | J(du/dx,dv/dx,du/dz,dv/dz) %s | tangente xz %s w %d | ex. local %s' % (A, k[0], k[1], k[2], tuple(round(v, 1) for v in ex[k])))
