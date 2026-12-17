"""T06/T07 (26/11): acha chão sobreposto pela conta, sem Unity.
Entra o pickle do cena_chao.py (faces de chão em coordenadas do mundo, por renderer/submalha). Cada pedaço é rasterizado
numa grade de CEL m (centro da célula dentro do triângulo -> altura do plano ali). Duas faces de pedaços diferentes na
mesma célula com |dy| < DY_PISCA disputam o mesmo pixel (z-fighting = o piscar do T07); com DY_PISCA <= dy < DY_CAPA uma
cobre a outra (T06, chão por cima do chão). Sai a lista de pares com a área em m² e a altura de cada um.

Uso: python sobrepostos.py <chao.pkl> <saida.txt> [CEL]
"""
import sys, pickle, collections
import numpy as np

CEL = float(sys.argv[3]) if len(sys.argv) > 3 else 0.5
DY_PISCA = 0.02
DY_CAPA = 0.25


def rasterizar(tri):
    """tri: (n,3,3) -> (chaves int64, y float32) dos centros de célula dentro de cada triângulo."""
    if len(tri) == 0:
        return np.zeros(0, np.int64), np.zeros(0, np.float32)
    x = tri[:, :, 0].astype(np.float64); z = tri[:, :, 2].astype(np.float64); y = tri[:, :, 1].astype(np.float64)
    ix0 = np.ceil(x.min(1) / CEL - 0.5).astype(np.int64); ix1 = np.floor(x.max(1) / CEL - 0.5).astype(np.int64)
    iz0 = np.ceil(z.min(1) / CEL - 0.5).astype(np.int64); iz1 = np.floor(z.max(1) / CEL - 0.5).astype(np.int64)
    nx = np.maximum(ix1 - ix0 + 1, 0); nz = np.maximum(iz1 - iz0 + 1, 0)
    cnt = nx * nz
    ok = cnt > 0
    ks, ys = [], []
    idx = np.nonzero(ok)[0]
    # em blocos para não estourar memória
    bloco = []
    soma = 0
    for i in idx:
        bloco.append(i); soma += cnt[i]
        if soma > 4_000_000:
            k, yy = _bloco(np.array(bloco), x, y, z, ix0, iz0, nx, nz, cnt); ks.append(k); ys.append(yy); bloco = []; soma = 0
    if bloco:
        k, yy = _bloco(np.array(bloco), x, y, z, ix0, iz0, nx, nz, cnt); ks.append(k); ys.append(yy)
    if not ks:
        return np.zeros(0, np.int64), np.zeros(0, np.float32)
    return np.concatenate(ks), np.concatenate(ys)


def _bloco(b, x, y, z, ix0, iz0, nx, nz, cnt):
    c = cnt[b]
    t = np.repeat(b, c)
    off = np.arange(c.sum()) - np.repeat(np.cumsum(c) - c, c)
    cx = ix0[t] + off % nx[t]; cz = iz0[t] + off // nx[t]
    px = (cx + 0.5) * CEL; pz = (cz + 0.5) * CEL
    x0, x1, x2 = x[t, 0], x[t, 1], x[t, 2]; z0, z1, z2 = z[t, 0], z[t, 1], z[t, 2]
    d = (z1 - z2) * (x0 - x2) + (x2 - x1) * (z0 - z2)
    d = np.where(np.abs(d) < 1e-12, 1e-12, d)
    l0 = ((z1 - z2) * (px - x2) + (x2 - x1) * (pz - z2)) / d
    l1 = ((z2 - z0) * (px - x2) + (x0 - x2) * (pz - z2)) / d
    l2 = 1 - l0 - l1
    e = -1e-6
    dentro = (l0 >= e) & (l1 >= e) & (l2 >= e)
    yy = l0 * y[t, 0] + l1 * y[t, 1] + l2 * y[t, 2]
    k = (cx[dentro] << 32) ^ (cz[dentro] & 0xffffffff)
    return k, yy[dentro].astype(np.float32)


def main():
    pecas = pickle.load(open(sys.argv[1], 'rb'))
    K, Y, P = [], [], []
    for i, p in enumerate(pecas):
        k, y = rasterizar(p['tri'])
        if len(k) == 0:
            continue
        # uma altura por célula por pedaço (a mais alta, se a própria malha dobrar sobre si mesma)
        o = np.lexsort((-y, k)); k = k[o]; y = y[o]
        u = np.ones(len(k), bool); u[1:] = k[1:] != k[:-1]
        K.append(k[u]); Y.append(y[u]); P.append(np.full(u.sum(), i, np.int32))
    K = np.concatenate(K); Y = np.concatenate(Y); P = np.concatenate(P)
    o = np.lexsort((Y, K)); K = K[o]; Y = Y[o]; P = P[o]
    pares = collections.defaultdict(lambda: [0, 0.0, 0.0, None, None])  # n, soma dy, max dy, ycel, xz
    inicio = np.nonzero(np.r_[True, K[1:] != K[:-1]])[0]
    fim = np.r_[inicio[1:], len(K)]
    multi = np.nonzero(fim - inicio > 1)[0]
    for j in multi:
        a, b = inicio[j], fim[j]
        for u in range(a, b):
            for v in range(u + 1, b):
                dy = float(Y[v] - Y[u])
                if dy >= DY_CAPA:
                    break
                pa, pb = int(P[u]), int(P[v])   # pb é o de cima (ou igual)
                if pecas[pa]['go'] == pecas[pb]['go'] and pecas[pa]['sub'] == pecas[pb]['sub']:
                    continue
                r = pares[(pa, pb)]
                r[0] += 1; r[1] += dy; r[2] = max(r[2], dy)
                if r[3] is None:
                    kk = int(K[u]); cx = kk >> 32; cz = np.int32(np.uint32(kk & 0xffffffff))
                    r[3] = float(Y[u]); r[4] = ((cx + 0.5) * CEL, (int(cz) + 0.5) * CEL)
    linhas = []
    for (pa, pb), (n, s, mx, y0, xz) in sorted(pares.items(), key=lambda kv: -kv[1][0]):
        area = n * CEL * CEL
        if area < 0.5:
            continue
        A, B = pecas[pa], pecas[pb]
        tipo = 'PISCA' if s / n < DY_PISCA else 'CAPA'
        linhas.append('%s\t%.1f m2\tdy_medio=%.3f max=%.3f\ty=%.3f\tem=(%.1f, %.1f)\n  BAIXO: %s [sub %d] %s %s ativo=%s\n  CIMA:  %s [sub %d] %s %s ativo=%s' % (
            tipo, area, s / n, mx, y0, xz[0], xz[1],
            A['caminho'], A['sub'], A['mat'].split('/')[-1], A['malha'].split('/')[-1], A['ativo'],
            B['caminho'], B['sub'], B['mat'].split('/')[-1], B['malha'].split('/')[-1], B['ativo']))
    open(sys.argv[2], 'w', encoding='utf-8').write('\n'.join(linhas) + '\n')
    print(len(linhas), 'pares; células', len(K))


if __name__ == '__main__':
    main()
