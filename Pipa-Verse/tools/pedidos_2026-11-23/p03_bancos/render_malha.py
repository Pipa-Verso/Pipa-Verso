"""Desenha uma malha (lista de pos/idx) em 3 vistas num PNG, cada submalha numa cor."""
import sys, matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d.art3d import Poly3DCollection
def desenhar(m, saida, titulo=''):
    cores = ['#8b5a2b', '#444444', '#c08040', '#3060c0', '#40a040', '#a040a0']
    fig = plt.figure(figsize=(15, 5))
    for k, (el, az) in enumerate([(25, -60), (90, -90), (0, 0)]):
        ax = fig.add_subplot(1, 3, k + 1, projection='3d')
        for si, (fb, ic) in enumerate(m['subs']):
            st = fb // (2 if m['fmt'] == '0' else 4)
            tris = [[(m['pos'][m['idx'][i + j]][0], m['pos'][m['idx'][i + j]][2], m['pos'][m['idx'][i + j]][1]) for j in range(3)]
                    for i in range(st, st + ic, 3)]
            ax.add_collection3d(Poly3DCollection(tris, facecolor=cores[si % 6], edgecolor='k', linewidths=0.2, alpha=0.9))
        xs = [p[0] for p in m['pos']]; ys = [p[1] for p in m['pos']]; zs = [p[2] for p in m['pos']]
        r = max(max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)) / 2 or 1
        cx, cy, cz = (max(xs) + min(xs)) / 2, (max(zs) + min(zs)) / 2, (max(ys) + min(ys)) / 2
        ax.set_xlim(cx - r, cx + r); ax.set_ylim(cy - r, cy + r); ax.set_zlim(cz - r, cz + r)
        ax.view_init(el, az); ax.set_title(titulo)
    plt.tight_layout(); plt.savefig(saida, dpi=80); plt.close()
if __name__ == '__main__':
    sys.path.insert(0, '.')
    from ler_malha_yaml import ler
    for m in ler(sys.argv[1], nome=sys.argv[2]):
        desenhar(m, sys.argv[3], m['nome'])
