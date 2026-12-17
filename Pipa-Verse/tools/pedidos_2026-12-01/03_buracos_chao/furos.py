"""L03: grade visível × colisão a partir do pkl do sonda.py.
Uso: python furos.py <sonda.pkl> [passo]
Para cada ponto da grade: altura da face visível mais alta (ny>0,7) e alturas das faces de colisão para cima (ny>0,5).
FURO = visível no ponto e nenhuma colisão a até TOL abaixo/acima dela (o pé atravessa); diz em que colisão ele cai (a próxima abaixo).
"""
import sys, pickle, re
import numpy as np

TOL = 0.25


def alturas(T, pts, nymin):
    """Para cada triângulo com ny>nymin, alturas nos pontos da grade dentro dele. Devolve lista (idx_pts, y, id_tri)."""
    T = T.astype(np.float64)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    ln = np.linalg.norm(n, axis=1); ok = ln > 1e-12
    ny = np.zeros(len(T)); ny[ok] = n[ok, 1] / ln[ok]
    out_i, out_y = [], []
    for t in T[ny > nymin]:
        x0, x1 = t[:, 0].min(), t[:, 0].max(); z0, z1 = t[:, 2].min(), t[:, 2].max()
        m = (pts[:, 0] >= x0 - 1e-5) & (pts[:, 0] <= x1 + 1e-5) & (pts[:, 1] >= z0 - 1e-5) & (pts[:, 1] <= z1 + 1e-5)
        if not m.any():
            continue
        idx = np.where(m)[0]; p = pts[idx]
        a, b, c = t[0, [0, 2]], t[1, [0, 2]], t[2, [0, 2]]
        v0, v1, v2 = c - a, b - a, p - a
        d00, d01, d11 = v0 @ v0, v0 @ v1, v1 @ v1
        d20, d21 = v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01
        if abs(den) < 1e-14:
            continue
        u = (d11 * d20 - d01 * d21) / den; v = (d00 * d21 - d01 * d20) / den
        dentro = (u >= -1e-5) & (v >= -1e-5) & (u + v <= 1 + 1e-5)
        y = t[0, 1] + u * (t[2, 1] - t[0, 1]) + v * (t[1, 1] - t[0, 1])
        out_i.append(idx[dentro]); out_y.append(y[dentro])
    if not out_i:
        return np.zeros(0, int), np.zeros(0)
    return np.concatenate(out_i), np.concatenate(out_y)


def main():
    r = pickle.load(open(sys.argv[1], 'rb'))
    passo = float(sys.argv[2]) if len(sys.argv) > 2 else 0.5
    X0, X1, Z0, Z1 = r['reg']
    xs = np.arange(X0, X1 + 1e-6, passo); zs = np.arange(Z0, Z1 + 1e-6, passo)
    GX, GZ = np.meshgrid(xs, zs, indexing='ij'); pts = np.stack([GX.ravel(), GZ.ravel()], 1)
    N = len(pts)
    vis_top = np.full(N, -1e9); vis_quem = np.full(N, -1)
    col_y = [[] for _ in range(N)]; col_q = [[] for _ in range(N)]
    for k, it in enumerate(r['itens']):
        if not it['ativo'] or it['trig']:
            continue
        if it['kind'] == 'vis':
            if it.get('layer') == 15 or re.search(r'Folha|Tronco|arvore|Fios_|Ramal_|Varal|CaixaDagua|Guarnicao|Poste|Toldo|Antena|Placa|Planta|Copa', it['cam'] + it['malha']):
                continue
            i, y = alturas(it['tri'], pts, 0.9)
            for ii, yy in zip(i, y):
                if yy > vis_top[ii]:
                    vis_top[ii] = yy; vis_quem[ii] = k
        else:
            i, y = alturas(it['tri'], pts, 0.5)
            for ii, yy in zip(i, y):
                col_y[ii].append(yy); col_q[ii].append(k)
    furo = np.zeros(N, bool); semnada = np.zeros(N, bool); cai_em = [None] * N
    for ii in range(N):
        if vis_top[ii] < -1e8:
            continue
        ys = np.array(col_y[ii])
        if len(ys) and np.any(np.abs(ys - vis_top[ii]) <= TOL):
            continue
        furo[ii] = True
        abaixo = ys[ys < vis_top[ii] - TOL] if len(ys) else ys
        if len(abaixo):
            j = int(np.argmax(np.where(ys < vis_top[ii] - TOL, ys, -1e9)))
            cai_em[ii] = (float(ys[j]), col_q[ii][j])
        else:
            semnada[ii] = True
    com_vis = (vis_top > -1e8).sum()
    print('região x %.0f..%.0f z %.0f..%.0f, passo %.2f m: %d pontos, %d com chão visível' % (X0, X1, Z0, Z1, passo, N, com_vis))
    print('FUROS (visível sem colisão a ±%.2f m): %d pontos = %.1f m²; destes SEM colisão nenhuma embaixo: %d' % (TOL, furo.sum(), furo.sum() * passo * passo, semnada.sum()))
    # quem é o chão visível nos furos e onde cai
    from collections import Counter
    cv = Counter(vis_quem[furo]); print('chão VISÍVEL nos furos (objeto | malha | pontos):')
    for k, n in cv.most_common(15):
        it = r['itens'][k]; print('  %5d  %s | %s | %s L%s' % (n, it['cena'], it['cam'][-90:], it['malha'][-70:], it['layer']))
    cc = Counter(c[1] for c in cai_em if c); print('colisão onde o jogador PARA depois de cair (a próxima abaixo):')
    for k, n in cc.most_common(10):
        it = r['itens'][k]; print('  %5d  %s | %s | %s' % (n, it['cena'], it['cam'][-90:], it['malha'][-70:]))
    if furo.any():
        f = pts[furo]
        quedas = [vis_top[i] - cai_em[i][0] for i in np.where(furo)[0] if cai_em[i]]
        print('caixa dos furos x %.1f..%.1f z %.1f..%.1f; altura da queda: mediana %.2f m, máx %.2f m' % (
            f[:, 0].min(), f[:, 0].max(), f[:, 1].min(), f[:, 1].max(), np.median(quedas) if quedas else 0, max(quedas) if quedas else 0))
        # exemplos
        for i in np.where(furo)[0][:: max(1, furo.sum() // 12)][:12]:
            print('   ex (%.1f; %.2f; %.1f) visível=%s  cai em %s' % (pts[i, 0], vis_top[i], pts[i, 1], r['itens'][vis_quem[i]]['cam'][-50:],
                                                                   ('y=%.2f %s' % (cai_em[i][0], r['itens'][cai_em[i][1]]['cam'][-50:])) if cai_em[i] else 'NADA'))
    # mapa ASCII 1 caractere = 1 ponto (amostrado a 1 m se a região for grande)
    step = max(1, int(round(1.0 / passo)))
    nx, nz = len(xs), len(zs)
    V = (vis_top > -1e8).reshape(nx, nz); F = furo.reshape(nx, nz)
    print('mapa (x %.0f→%.0f direita, z %.0f embaixo→%.0f em cima): # chão com colisão, X FURO, . sem chão visível' % (X0, X1, Z0, Z1))
    for zi in range(nz - 1, -1, -step):
        print('  ' + ''.join('X' if F[xi, zi] else ('#' if V[xi, zi] else '.') for xi in range(0, nx, step)))
    pickle.dump({'pts': pts, 'vis_top': vis_top, 'furo': furo, 'cai_em': cai_em}, open(sys.argv[1].replace('.pkl', '_furos.pkl'), 'wb'))
    print('avisos (malha não lida perto da região):', len(r['avisos']))
    for a in r['avisos'][:15]:
        print('  ', a)


if __name__ == '__main__':
    main()
