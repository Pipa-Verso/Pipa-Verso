import numpy as np
me = M.data
nomes = [gg.name for gg in M.vertex_groups]
pose(QT); bpy.context.view_layer.update(); c1, _ = malha_atual()
L1 = np.linalg.norm(c1[ed[:, 0]] - c1[ed[:, 1]], axis=1); L0a = np.linalg.norm(c0[ed[:, 0]] - c0[ed[:, 1]], axis=1)
rr = np.where(L0a > 1e-5, L1 / np.maximum(L0a, 1e-9), 1)
top = np.argsort(-rr)[:4000]
from collections import Counter
cnt = Counter(); zs = []
for e in top:
    v = ed[e, 0]
    if c0[v, 0] < 0: continue
    cnt[dom[v]] += 1; zs.append(c0[v])
zs = np.array(zs); print("vértices mais esticados (lado esq):", cnt.most_common(6))
print("faixa x", zs[:, 0].min().round(3), zs[:, 0].max().round(3), " y", zs[:, 1].min().round(3), zs[:, 1].max().round(3), " z", zs[:, 2].min().round(3), zs[:, 2].max().round(3))
print("percentis x", np.percentile(zs[:, 0], [10, 50, 90]).round(3), "z", np.percentile(zs[:, 2], [10, 50, 90]).round(3))
a = cab_rest("LeftArm"); print("junta do braço (repouso)", tuple(round(x, 3) for x in a), "ombro", tuple(round(x, 3) for x in cab_rest("LeftShoulder")))
for e in top[:12]:
    v = ed[e, 0]; ws = sorted([(nomes[gg.group], round(gg.weight, 2)) for gg in me.vertices[v].groups], key=lambda t: -t[1])[:3]
    print(round(rr[e], 1), tuple(c0[v].round(3)), ws)
