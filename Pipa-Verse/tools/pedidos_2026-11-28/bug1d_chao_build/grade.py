"""bug1d: grade de 0,5 m — chão de colisão (face para cima, ny>0,5, y em [-0,5;0,6]) por ponto, cópia x projeto.
Uso: python grade.py web.pkl proj.pkl
"""
import sys, pickle
import numpy as np

YMIN, YMAX = -0.5, 0.6


def chao(res):
    pts = res['pts']
    tem = np.zeros(len(pts), bool); quem = [set() for _ in pts]; avesso = np.zeros(len(pts), bool)
    for ci, c in enumerate(res['cols']):
        T = c['tri']
        if T is None or not c.get('ativo', True) or c.get('trig'):
            continue
        T = T.astype(np.float64)
        n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
        ln = np.linalg.norm(n, axis=1); ok = ln > 1e-9
        ny = np.zeros(len(T)); ny[ok] = n[ok, 1] / ln[ok]
        for sinal, alvo in ((1, tem), (-1, avesso)):
            sel = ny * sinal > 0.5
            for t in T[sel]:
                x0, x1 = t[:, 0].min(), t[:, 0].max(); z0, z1 = t[:, 2].min(), t[:, 2].max()
                m = (pts[:, 0] >= x0 - 1e-4) & (pts[:, 0] <= x1 + 1e-4) & (pts[:, 1] >= z0 - 1e-4) & (pts[:, 1] <= z1 + 1e-4)
                if not m.any():
                    continue
                idx = np.where(m)[0]; p = pts[idx]
                a, b, cc = t[0, [0, 2]], t[1, [0, 2]], t[2, [0, 2]]
                v0, v1, v2 = cc - a, b - a, p - a
                d00, d01, d11 = v0 @ v0, v0 @ v1, v1 @ v1
                d20, d21 = v2 @ v0, v2 @ v1
                den = d00 * d11 - d01 * d01
                if abs(den) < 1e-12:
                    continue
                u = (d11 * d20 - d01 * d21) / den; v = (d00 * d21 - d01 * d20) / den
                dentro = (u >= -1e-4) & (v >= -1e-4) & (u + v <= 1 + 1e-4)
                y = t[0, 1] + u * (t[2, 1] - t[0, 1]) + v * (t[1, 1] - t[0, 1])
                ok2 = dentro & (y >= YMIN) & (y <= YMAX)
                for i in idx[ok2]:
                    alvo[i] = True
                    if sinal == 1:
                        quem[i].add(ci)
    return tem, avesso, quem


def main():
    w = pickle.load(open(sys.argv[1], 'rb')); p = pickle.load(open(sys.argv[2], 'rb'))
    tw, aw, qw = chao(w); tp, ap, qp = chao(p)
    pts = w['pts']
    print('pontos na grade:', len(pts))
    print('CÓPIA: com chão', tw.sum(), '| sem chão', (~tw).sum(), '| destes com face só AVESSO (para baixo)', (~tw & aw).sum())
    print('PROJETO: com chão', tp.sum(), '| sem chão', (~tp).sum(), '| avesso', (~tp & ap).sum())
    falta = tp & ~tw
    print('TEM NO PROJETO E FALTA NA CÓPIA:', falta.sum(), 'pontos')
    if falta.any():
        f = pts[falta]
        print('  caixa x %.1f..%.1f z %.1f..%.1f' % (f[:, 0].min(), f[:, 0].max(), f[:, 1].min(), f[:, 1].max()))
        cont = {}
        for i in np.where(falta)[0]:
            for ci in qp[i]:
                cont[ci] = cont.get(ci, 0) + 1
        for ci, n in sorted(cont.items(), key=lambda k: -k[1])[:15]:
            c = p['cols'][ci]
            print('  %5d pts  %s  %s | %s L%s' % (n, c['cena'], c['cam'][-80:], c['malha'][-60:], c.get('layer')))
    # mapa ASCII (x para a direita, z para cima): '#' chão nos dois, 'X' falta só na cópia, '.' sem chão nos dois, 'w' só na cópia
    xs = np.unique(pts[:, 0]); zs = np.unique(pts[:, 1])
    nx = len(xs)
    G = np.full((len(zs), nx), ' ')
    for i, (x, z) in enumerate(pts):
        r = len(zs) - 1 - np.searchsorted(zs, z); c = np.searchsorted(xs, x)
        G[r, c] = '#' if tw[i] and tp[i] else ('X' if tp[i] else ('w' if tw[i] else '.'))
    print('mapa: x %.0f -> %.0f (direita), z %.0f (baixo) -> %.0f (cima); # ambos, X falta na cópia, w só cópia, . nenhum'
          % (xs[0], xs[-1], zs[0], zs[-1]))
    for r in G:
        print('  ' + ''.join(r))
    # ponto do jogador
    j = np.argmin(np.hypot(pts[:, 0] + 34.5, pts[:, 1] - 57.25))
    print('ponto do jogador (-34,5; 57,25): cópia', tw[j], [w['cols'][c]['cam'][-60:] for c in qw[j]],
          '| projeto', tp[j], [p['cols'][c]['cam'][-60:] for c in qp[j]])
    pickle.dump({'tw': tw, 'tp': tp, 'pts': pts, 'qw': qw, 'qp': qp}, open('grade.pkl', 'wb'))


if __name__ == '__main__':
    main()
