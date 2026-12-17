import numpy as np
nomes = [gg.name for gg in M.vertex_groups]; me = M.data
pose(QT); bpy.context.view_layer.update(); c1, _ = malha_atual()
v0 = ed[:, 0]
area = (c0[v0, 0] > 0.11) & (c0[v0, 2] > 0.85) & (c0[v0, 2] < 1.30) & (c0[v0, 0] < 0.40)
L1 = np.linalg.norm(c1[ed[:, 0]] - c1[ed[:, 1]], axis=1); L0a = np.linalg.norm(c0[ed[:, 0]] - c0[ed[:, 1]], axis=1)
okk = area & (L0a > 1e-5); rr = L1[okk] / L0a[okk]; d = np.abs(np.log(rr))
print("camiseta axila/ombro esq: p95 %.0f%% p99 %.0f%% max %.0f%%" % tuple(100 * (np.exp(np.percentile(d, p)) - 1) for p in (95, 99, 100)))
idx = np.nonzero(okk)[0][np.argsort(-d)[:300]]
P = c0[ed[idx, 0]]
print("posição dos piores: x", np.percentile(P[:, 0], [10, 50, 90]).round(3), "y", np.percentile(P[:, 1], [10, 50, 90]).round(3), "z", np.percentile(P[:, 2], [10, 50, 90]).round(3))
from collections import Counter; print(Counter(dom[ed[idx, 0]]).most_common(5))
for e in idx[:10]:
    v = ed[e, 0]; ws = sorted([(nomes[gg.group], round(gg.weight, 2)) for gg in me.vertices[v].groups], key=lambda t: -t[1])[:3]
    print(round(L1[e] / L0a[e], 2), tuple(c0[v].round(3)), ws)
