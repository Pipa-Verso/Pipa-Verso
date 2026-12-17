# t09: sonda vertical — quais malhas (do inventário dado) cruzam a vertical (x, z) e em que alturas
import sys, pickle, numpy as np
sys.path.insert(0, '.')
import malhas
def sondar(itens, pts):
    por = {}
    for it in itens:
        for (x, z) in pts:
            if it['lo'][0] <= x <= it['hi'][0] and it['lo'][2] <= z <= it['hi'][2]: por.setdefault(it['path'], []).append((it, (x, z)))
    out = []
    for path, l in por.items():
        M = malhas.ler(path, {i['fid'] for i, _ in l})
        for it, (x, z) in l:
            m = M[it['fid']]
            if not m['subs']: continue
            v = (it['M'][:3, :3] @ m['v'].T).T + it['M'][:3, 3]; T = np.vstack(m['subs']); P = v[T]
            a, b, c = P[:, 0], P[:, 1], P[:, 2]
            d = (b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2]); ok = np.abs(d) > 1e-9; dd = np.where(ok, d, 1)
            l1 = ((b[:, 2] - c[:, 2]) * (x - c[:, 0]) + (c[:, 0] - b[:, 0]) * (z - c[:, 2])) / dd
            l2 = ((c[:, 2] - a[:, 2]) * (x - c[:, 0]) + (a[:, 0] - c[:, 0]) * (z - c[:, 2])) / dd
            h = ok & (l1 >= 0) & (l2 >= 0) & (1 - l1 - l2 >= 0)
            if h.any():
                y = (l1 * a[:, 1] + l2 * b[:, 1] + (1 - l1 - l2) * c[:, 1])[h]
                out.append(((x, z), it['cam'], sorted(set(np.round(y, 2).tolist()))[:6], it['mats']))
    return out
