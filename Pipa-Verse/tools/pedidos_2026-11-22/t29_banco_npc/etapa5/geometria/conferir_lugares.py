# Confere, na MALHA real de cada banco, os lugares que o código NOVO (tabela bancos_cidade.json) gera:
# raio para baixo no quadril (tem de bater no topo do assento), 5 cm antes da borda, logo depois da borda (tem de cair) e na face do encosto.
import os, sys, json, math
import numpy as np
S = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(S, 'bancos.py'), encoding='utf-8').read().split('res = []')[0]
g = {'__file__': os.path.join(S, 'bancos.py')}; exec(compile(src, 'bancos_base', 'exec'), g)
go, mf, malha, mundo, tr_do_go, ARQ = g['go'], g['mf'], g['malha'], g['mundo'], g['tr_do_go'], g['ARQ']
tab = {b['nome']: b for b in json.load(open(os.path.join(S, '..', 'bancos_cidade.json'), encoding='utf-8'))['bancos']}
RECUO = 0.187
def raio(pos, idx, x, z):
    """maior y da malha na vertical (x, z); None = não bate"""
    A, B, C = pos[idx[:, 0]], pos[idx[:, 1]], pos[idx[:, 2]]
    v0 = B[:, [0, 2]] - A[:, [0, 2]]; v1 = C[:, [0, 2]] - A[:, [0, 2]]; v2 = np.array([x, z]) - A[:, [0, 2]]
    d = v0[:, 0] * v1[:, 1] - v0[:, 1] * v1[:, 0]; ok = np.abs(d) > 1e-12
    u = np.where(ok, (v2[:, 0] * v1[:, 1] - v2[:, 1] * v1[:, 0]) / np.where(ok, d, 1), -1); w = np.where(ok, (v0[:, 0] * v2[:, 1] - v0[:, 1] * v2[:, 0]) / np.where(ok, d, 1), -1)
    m = ok & (u >= 0) & (w >= 0) & (u + w <= 1)
    if not m.any(): return None
    return float((A[m, 1] + u[m] * (B[m, 1] - A[m, 1]) + w[m] * (C[m, 1] - A[m, 1])).max())
tot = ruins = 0
for k, o in go.items():
    n = o['nome']
    if n not in tab or not o['ativo'] or k not in mf: continue
    m = malha(*mf[k]); Mx, ok = mundo(tr_do_go.get(k)); pos = (np.c_[m[1], np.ones(len(m[1]))] @ Mx.T)[:, :3]; idx = m[2]
    b = tab[n]; f = np.array([b['fx'], b['fz']]); f /= np.linalg.norm(f); e = np.array([f[1], -f[0]]); cap = max(1, min(4, int(b['comp'] / 0.65)))
    for q in range(cap):
        bk = np.array([b['bx'], b['bz']]) + e * ((q + 0.5) / cap - 0.5) * b['comp'] * 0.85
        hq = bk - f * RECUO
        y_q = raio(pos, idx, *hq); y_b = raio(pos, idx, *(bk - f * 0.05)); y_f = raio(pos, idx, *(bk + f * 0.03)); y_e = raio(pos, idx, *(bk - f * (b['fundo'] + 0.03)))
        y_ch = raio(pos, idx, *(bk + f * 0.45))
        okq = y_q is not None and abs(y_q - b['topo']) < 0.012 and y_b is not None and abs(y_b - b['topo']) < 0.012 and (y_f is None or y_f < b['topo'] - 0.05) and y_e is not None and y_e > b['topo'] + 0.15 and y_ch is None
        tot += 1; ruins += not okq
        print('%-20s #%d quadril (%.3f, %.3f): topo da malha %s (tabela %.3f) | 5 cm antes da borda %s | 3 cm depois da borda %s | encosto a %.0f mm atrás do quadril, topo %s | chegada livre %s -> %s' % (
            n, q, hq[0], hq[1], '%.3f' % y_q if y_q is not None else 'NADA', b['topo'], '%.3f' % y_b if y_b is not None else 'NADA', '%.3f' % y_f if y_f is not None else 'cai', (b['fundo'] - RECUO) * 1000,
            '%.3f' % y_e if y_e is not None else 'NADA', y_ch is None, 'ok' if okq else 'ERRADO'))
print('lugares pelo código novo: %d; errados: %d' % (tot, ruins))
