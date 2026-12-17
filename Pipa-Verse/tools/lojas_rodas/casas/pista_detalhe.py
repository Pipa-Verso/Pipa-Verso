# 17/10/2026 lojas_casas: detalhe de um retângulo da pista (células, desnível, entorno até 8 m)
import sys, collections
from pista_busca import ler, tipo
def detalhe(b, x0, z0, W, D):
    G = ler(b); pts = [(x0 + i, z0 + k) for i in range(0, W + 1, 2) for k in range(0, D + 1, 2)]
    ys = [G[p][0] for p in pts]; nav = sum(G[p][1] for p in pts)
    dentro = collections.Counter(); topos = collections.Counter()
    for p in pts:
        y, nv, top, ob = G[p]; topos[top.split('/')[-1] + '@' + tipo(top)] += 1
        if ob: dentro[ob.split('/')[-1]] += 1
    print('ret x %d..%d z %d..%d: y %.2f..%.2f (desn %.2f) nav %d/%d' % (x0, x0 + W, z0, z0 + D, min(ys), max(ys), max(ys) - min(ys), nav, len(pts)))
    print('  chão:', dict(topos)); print('  obstáculos dentro:', dict(dentro))
    for lado, cel in (('oeste(-x)', [(x0 - d, z0 + k) for d in (2, 4, 6, 8) for k in range(0, D + 1, 2)]), ('leste(+x)', [(x0 + W + d, z0 + k) for d in (2, 4, 6, 8) for k in range(0, D + 1, 2)]),
                      ('sul(-z)', [(x0 + i, z0 - d) for d in (2, 4, 6, 8) for i in range(0, W + 1, 2)]), ('norte(+z)', [(x0 + i, z0 + D + d) for d in (2, 4, 6, 8) for i in range(0, W + 1, 2)])):
        c = collections.Counter(); o = collections.Counter()
        for p in cel:
            if p in G:
                y, nv, top, ob = G[p]; c[tipo(top) + ':' + top.split('/')[-1]] += 1
                if ob: o[ob.split('/')[-1]] += 1
        print('  %s até 8 m: chão %s | objetos %s' % (lado, dict(c.most_common(5)), dict(o.most_common(6))))
if __name__ == '__main__':
    detalhe(sys.argv[1], *map(int, sys.argv[2:6]))
