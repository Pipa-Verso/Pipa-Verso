# O12L (15/11): para cada prédio em cima da rua, procura o menor deslocamento (grade de 0,25 m) que deixa:
#  - o CORPO (caixa do colisor) só em lote/quarteirão/grama (L ou ?): nada de asfalto (A), calçada pública (C) ou outra construção (X);
#  - a caixa VISÍVEL (sacadas, marquises) sem asfalto (com 0,3 m de folga) e sem outra construção; pode passar por cima da calçada.
# Objetos pequenos (o: árvore, poste, banco) embaixo do corpo são contados (vão ser mudados de lugar depois).
# Se nenhum deslocamento serve, diz quanto teria de encolher. Uso: python mover.py  -> mover.json + mover_<nome>.png
import json, glob, math, sys, numpy as np
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
res_all = {}
for f in sorted(glob.glob('raster_*.json')):
    R = json.load(open(f, encoding='utf-8'))
    G = np.array([list(l) for l in R['linhas']]); r = R['res']; x0, z0 = R['x0'], R['z0']; nz, nx = G.shape
    def integ(mask):
        I = np.zeros((nz + 1, nx + 1), int); I[1:, 1:] = np.cumsum(np.cumsum(mask, 0), 1); return I
    I = {k: integ(np.isin(G, list(v))) for k, v in {'A': 'A', 'C': 'C', 'X': 'X', 'o': 'o'}.items()}
    def soma(k, xa, xb, za, zb):     # retângulo em metros do mundo -> células
        i0 = max(0, int(math.floor((xa - x0) / r))); i1 = min(nx, int(math.ceil((xb - x0) / r)))
        j0 = max(0, int(math.floor((za - z0) / r))); j1 = min(nz, int(math.ceil((zb - z0) / r)))
        if i1 <= i0 or j1 <= j0: return 0
        A = I[k]; return A[j1, i1] - A[j0, i1] - A[j1, i0] + A[j0, i0]
    yaw = round(R['yaw']) % 360; px, pz = R['p'][0], R['p'][2]
    def mundo(mn, mx):   # caixa local (x, z) girada por yaw (múltiplo de 90) -> caixa no mundo
        cs = [(mn[0], mn[2]), (mn[0], mx[2]), (mx[0], mn[2]), (mx[0], mx[2])]; th = math.radians(yaw); out = []
        for lx, lz in cs: out.append((px + lx * math.cos(th) + lz * math.sin(th), pz - lx * math.sin(th) + lz * math.cos(th)))
        xs = [a for a, _ in out]; zs = [b for _, b in out]; return min(xs), max(xs), min(zs), max(zs)
    col = mundo(R['col_min'], R['col_max']); vis = mundo(R['vis_min'], R['vis_max'])
    e = 0.05
    def ok(dx, dz):
        cx = (col[0] + dx + e, col[1] + dx - e, col[2] + dz + e, col[3] + dz - e)
        if soma('A', *cx) or soma('C', *cx) or soma('X', *cx): return None
        vx = (vis[0] + dx - 0.3, vis[1] + dx + 0.3, vis[2] + dz - 0.3, vis[3] + dz + 0.3)
        if soma('A', *vx): return None
        vx2 = (vis[0] + dx + e, vis[1] + dx - e, vis[2] + dz + e, vis[3] + dz - e)
        if soma('X', *vx2): return None
        return soma('o', *cx)
    antes = dict(A=soma('A', col[0], col[1], col[2], col[3]) * r * r, C=soma('C', col[0], col[1], col[2], col[3]) * r * r,
                 Avis=soma('A', vis[0], vis[1], vis[2], vis[3]) * r * r)
    melhor = None
    for dx in np.arange(-15, 15.001, 0.25):
        for dz in np.arange(-15, 15.001, 0.25):
            d = math.hypot(dx, dz)
            if melhor and d > melhor[0] + 1e-6: continue
            o = ok(dx, dz)
            if o is None: continue
            if melhor is None or d < melhor[0] - 1e-6 or (abs(d - melhor[0]) < 1e-6 and o < melhor[3]): melhor = (d, dx, dz, o)
    out = dict(antes_m2=antes, col=col, vis=vis, yaw=yaw, p=[px, pz])
    if melhor: out.update(d=round(melhor[0], 2), dx=float(melhor[1]), dz=float(melhor[2]), objetos_celulas=int(melhor[3]))
    else: out['d'] = None
    res_all[R['nome']] = out
    print(R['nome'], 'antes', {k: round(v, 1) for k, v in antes.items()}, '->', 'SEM LUGAR' if not melhor else f"mover dx {melhor[1]:+.2f} dz {melhor[2]:+.2f} ({melhor[0]:.2f} m), células de objeto {melhor[3]}")
    # figura
    cores = {'A': (0.3, 0.3, 0.3), 'C': (0.8, 0.8, 0.8), 'L': (0.75, 0.85, 0.6), 'X': (0.85, 0.3, 0.3), 'o': (0.2, 0.6, 0.2), '?': (1, 1, 1)}
    img = np.zeros((nz, nx, 3))
    for k, c in cores.items(): img[G == k] = c
    fig, ax = plt.subplots(figsize=(8, 8)); ax.imshow(img, origin='lower', extent=[x0, x0 + nx * r, z0, z0 + nz * r])
    def ret(b, cor, ls='-'): ax.plot([b[0], b[1], b[1], b[0], b[0]], [b[2], b[2], b[3], b[3], b[2]], color=cor, ls=ls, lw=1.5)
    ret(col, 'blue'); ret(vis, 'blue', '--')
    if melhor: ret((col[0] + melhor[1], col[1] + melhor[1], col[2] + melhor[2], col[3] + melhor[2]), 'magenta'); ret((vis[0] + melhor[1], vis[1] + melhor[1], vis[2] + melhor[2], vis[3] + melhor[2]), 'magenta', '--')
    ax.set_title(f"{R['nome'][:40]}  azul=hoje  magenta=proposto"); fig.savefig(f"mover_{R['nome']}.png", dpi=80); plt.close(fig)
json.dump(res_all, open('mover.json', 'w'), indent=1)
