import sys, os, struct, numpy as np, matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection
from ler import ler
import json
R = os.path.join('..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Resources', 'Multidao')
def lerl(nome, n):
    b = open(os.path.join(R, f'{nome}_l{n}.bytes'), 'rb').read(); o = 0
    K, F, dur, alt, ns = struct.unpack_from('<iiffi', b, o); o += 20; subs = []
    for _ in range(ns):
        mi, c = struct.unpack_from('<ii', b, o); o += 8; subs.append(np.frombuffer(b, '<i4', c, o).reshape(-1, 3)); o += c * 4
    uv = np.frombuffer(b, '<f4', K * 2, o).reshape(K, 2); o += K * 8
    P = np.frombuffer(b, '<f2', F * K * 3, o).reshape(F, K, 3).astype(np.float32)
    return subs, P
def desenhar(ax, subs, P, titulo):
    cores = plt.cm.tab20(np.linspace(0, 1, len(subs)))
    polys, cs, zs = [], [], []
    for s, c in zip(subs, cores):
        for t in s: tri = P[t]; polys.append(tri[:, [2, 1]]); cs.append(c); zs.append(tri[:, 0].mean())
    o = np.argsort(zs)
    ax.add_collection(PolyCollection([polys[i] for i in o], facecolors=[cs[i] for i in o], edgecolors='k', linewidths=0.1))
    ax.set_xlim(-0.6, 0.6); ax.set_ylim(0, 1.7); ax.set_aspect('equal'); ax.set_title(titulo, fontsize=8); ax.axis('off')
nomes = sys.argv[1:] or ['moradora_alegre', 'seu_ze__idoso']
fig, axs = plt.subplots(len(nomes), 4, figsize=(12, 4.2 * len(nomes)))
for r, nome in enumerate(nomes):
    d = ler(os.path.join('dump', nome + '.bin')); meta = json.load(open(os.path.join('dump', nome + '.json')))
    keep = [i for i, s in enumerate(meta['submalhas']) if s['fonte'] < 1000]
    P = d['P'].copy(); us = np.unique(np.concatenate([d['subs'][i].ravel() for i in keep]))
    P[:, :, 0] -= (P[0, us, 0].min() + P[0, us, 0].max()) / 2; P[:, :, 2] -= (P[0, us, 2].min() + P[0, us, 2].max()) / 2
    desenhar(axs[r, 0], [d['subs'][i] for i in keep], P[0], f'{nome} original q0 (lado)')
    s1, P1 = lerl(nome, 1); s2, P2 = lerl(nome, 2)
    desenhar(axs[r, 1], s1, P1[0], 'L1 q0'); desenhar(axs[r, 2], s1, P1[12], 'L1 q12'); desenhar(axs[r, 3], s2, P2[0], 'L2 q0')
plt.tight_layout(); plt.savefig('previa_lods.png', dpi=80)
