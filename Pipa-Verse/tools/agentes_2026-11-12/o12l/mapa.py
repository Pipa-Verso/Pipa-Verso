import json, sys, numpy as np, matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from shapely.geometry import Polygon, box
REDE = sys.argv[1]; SAIDA = sys.argv[2]
R = json.load(open(REDE, encoding='utf-8')); C = json.load(open('caixas.json', encoding='utf-8'))
M = json.load(open('../../malha/malha.json'))
def tris(nome, x0, x1, z0, z1):
    m = M.get(nome); out = []
    if not m or not m['t']: return out
    V = np.array(m['v']); T = np.array(m['t'])
    P = V[T][:, :, :2]
    sel = (P[:, :, 0].max(1) > x0) & (P[:, :, 0].min(1) < x1) & (P[:, :, 1].max(1) > z0) & (P[:, :, 1].min(1) < z1)
    return P[sel]
casos = {'72': (232, 320, 30), 'B58': (476, 433, 28), '52': (528, 383, 25), 'beira': (-207, 233, 30), '93': (420, 360, 30), '15': (418, 520, 25), '99': (222, 437, 25)}
fig, axs = plt.subplots(2, 4, figsize=(28, 14)); axs = axs.ravel()
for ax, (nome, (cx, cz, r)) in zip(axs, casos.items()):
    x0, x1, z0, z1 = cx - r, cx + r, cz - r, cz + r
    for n, cor in (('Calcadas', '#ccc'), ('Asfalto', '#555')):
        for t in tris(n, x0, x1, z0, z1): ax.fill(t[:, 0], t[:, 1], color=cor, lw=0)
    for k in M:
        if k.startswith('Asfalto_'):
            for t in tris(k, x0, x1, z0, z1): ax.fill(t[:, 0], t[:, 1], color='#555', lw=0)
    for c in C:
        if abs(c['c'][0] - cx) > r + 20 or abs(c['c'][2] - cz) > r + 20: continue
        hz = sorted([np.array(c[k]) for k in ('ax', 'ay', 'az')], key=lambda v: abs(v[1]))[:2]
        u = np.array([hz[0][0], hz[0][2]]); v = np.array([hz[1][0], hz[1][2]]); p = np.array([c['c'][0], c['c'][2]])
        q = np.array([p + u + v, p - u + v, p - u - v, p + u - v, p + u + v])
        ax.plot(q[:, 0], q[:, 1], color='red' if c['tipo'] == 'lp' else 'orange', lw=2 if c['tipo'] == 'lp' else 0.6)
        if c['tipo'] == 'lp': ax.text(p[0], p[1], c['dono'][3:20], color='red', fontsize=8, ha='center', clip_on=True)
    for f in R['faixas']:
        P = np.array(f['pts'])
        if (P[:, 0].max() < x0 or P[:, 0].min() > x1 or P[:, 1].max() < z0 or P[:, 1].min() > z1): continue
        ax.plot(P[:, 0], P[:, 1], color='cyan', lw=1.2); m = P[len(P) // 2]
        ax.plot([P[-1][0]],[P[-1][1]],'o',color='cyan',ms=4,clip_on=True)
        ax.text(m[0], m[1], str(f['id']), color='blue', fontsize=9, clip_on=True)
    for c in R['conexoes']:
        P = np.array(c['pts'])
        if (P[:, 0].max() < x0 or P[:, 0].min() > x1 or P[:, 1].max() < z0 or P[:, 1].min() > z1): continue
        ax.plot(P[:, 0], P[:, 1], color='lime', lw=0.6)
    ax.set_xlim(x0, x1); ax.set_ylim(z0, z1); ax.set_aspect('equal'); ax.set_title(nome + ' (x horizontal, z vertical)')
plt.savefig(SAIDA, dpi=70)
