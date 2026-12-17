"""L03 (01/12): MAPA INTEIRO — para cada objeto com MeshFilter+MeshRenderer E colisor, o chão que ele DESENHA (face para cima,
ny > 0,9) tem colisão embaixo do pé? Lido do disco, sem Unity.

Passo 1 (por objeto): rasteriza a face de cima do visual numa grade de PASSO m e a face de cima (ny > 0,5) dos colisores do MESMO
objeto; ponto visual sem colisão a até ~TOL m = suspeito.
Passo 2 (global): o suspeito é conferido contra TODOS os colisores ativos da cena cuja caixa cobre o ponto (outro objeto pode ser o
chão ali). O que sobra = FURO: o jogador vê chão e atravessa.

Uso: python pares.py <raiz Assets> <cena.unity> <saida.txt> [x0 x1 z0 z1]
"""
import os, sys, pickle, re
import numpy as np
from collections import defaultdict
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sonda  # noqa
from sonda import ler, indice, quat_mat, ler_malha  # noqa

PASSO = 0.5
YB = 0.25          # faixa de altura (m): conta como coberto se a colisão está na mesma faixa ou na vizinha (≈ ±0,25–0,5 m)
AREA_MIN = float(os.environ.get("PARES_AREA_MIN", "1.0"))     # m² mínimos por objeto para listar (02/12: 0,25 na prova final)


def rasterizar(T, nymin):
    """T (n,3,3) mundo -> códigos int64 (ix, iz, ybin) dos pontos da grade dentro das faces com ny > nymin."""
    T = T.astype(np.float64)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    ln = np.linalg.norm(n, axis=1); ok = ln > 1e-12
    ny = np.zeros(len(T)); ny[ok] = n[ok, 1] / ln[ok]
    T = T[ny > nymin]
    out = []
    for t in T:
        x0, x1 = t[:, 0].min(), t[:, 0].max(); z0, z1 = t[:, 2].min(), t[:, 2].max()
        ix = np.arange(np.ceil(x0 / PASSO), np.floor(x1 / PASSO) + 1)
        iz = np.arange(np.ceil(z0 / PASSO), np.floor(z1 / PASSO) + 1)
        if len(ix) == 0 or len(iz) == 0:
            continue
        GX, GZ = np.meshgrid(ix, iz, indexing='ij'); gx = GX.ravel(); gz = GZ.ravel()
        px, pz = gx * PASSO, gz * PASSO
        a, b, c = t[0], t[1], t[2]
        v0x, v0z = c[0] - a[0], c[2] - a[2]; v1x, v1z = b[0] - a[0], b[2] - a[2]
        v2x, v2z = px - a[0], pz - a[2]
        d00 = v0x * v0x + v0z * v0z; d01 = v0x * v1x + v0z * v1z; d11 = v1x * v1x + v1z * v1z
        d20 = v2x * v0x + v2z * v0z; d21 = v2x * v1x + v2z * v1z
        den = d00 * d11 - d01 * d01
        if abs(den) < 1e-14:
            continue
        u = (d11 * d20 - d01 * d21) / den; v = (d00 * d21 - d01 * d20) / den
        m = (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6)
        if not m.any():
            continue
        y = a[1] + u[m] * (c[1] - a[1]) + v[m] * (b[1] - a[1])
        yb = np.floor((y + 200.0) / YB).astype(np.int64)
        out.append(((gx[m].astype(np.int64) + 100000) << 40) | ((gz[m].astype(np.int64) + 100000) << 20) | yb)
    return np.concatenate(out) if out else np.zeros(0, np.int64)


def viz(cod):
    """Códigos com a faixa de altura vizinha (±1) — tolerância."""
    return np.concatenate([cod - 1, cod, cod + 1])


def dec(cod):
    ix = (cod >> 40) - 100000; iz = ((cod >> 20) & 0xFFFFF) - 100000; yb = cod & 0xFFFFF
    return ix * PASSO, iz * PASSO, yb * YB - 200.0


def main():
    raiz, cena, saida = sys.argv[1], sys.argv[2], sys.argv[3]
    reg = tuple(map(float, sys.argv[4:8])) if len(sys.argv) >= 8 else None
    g = indice(raiz)
    docs = ler(cena)
    tr_by_go = {d['go']: d for d in docs.values() if d['t'] in (4, 224) and 'go' in d}
    comp = defaultdict(lambda: defaultdict(list))
    for d in docs.values():
        if 'go' in d and d['t'] in (23, 33, 64, 65) and not d['st']:
            comp[d['go']][d['t']].append(d)
    wc = {}

    def mundo(tid):
        if tid in wc:
            return wc[tid]
        t = docs[tid]
        M = np.eye(4)
        M[:3, :3] = quat_mat(t.get('rot', [0, 0, 0, 1])) * np.array(t.get('esc', [1, 1, 1]))
        M[:3, 3] = t.get('pos', [0, 0, 0])
        f = t.get('father')
        if f and f != '0' and f in docs and docs[f]['t'] in (4, 224):
            M = mundo(f) @ M
        wc[tid] = M
        return M

    def cadeia(go):
        nomes, ativo = [], True
        while go and go in docs:
            nomes.append(docs[go].get('name', '?'))
            if docs[go].get('ativo') is False:
                ativo = False
            t = tr_by_go.get(go)
            if not t or t.get('father') in (None, '0') or t['father'] not in docs:
                break
            go = docs[t['father']].get('go')
        return '/'.join(reversed(nomes)), ativo

    def tris(mf, M):
        mp = g.get(mf[1]) if mf and mf[1] else None
        if mp is None or not mp.endswith('.asset'):
            return None, str(mp or mf)
        m = ler_malha(raiz + '/' + mp, mf[0])
        if m is None or len(m[1]) == 0:
            return None, mp
        nome, pos, subs = m
        P = pos @ M[:3, :3].T + M[:3, 3]
        tt = np.concatenate([s for s in subs if len(s)]) if any(len(s) for s in subs) else np.zeros((0, 3), int)
        T = P[tt]
        if len(T) == 0:
            return None, mp
        if np.linalg.det(M[:3, :3]) < 0:
            T = T[:, [0, 2, 1]]
        return T, mp + ':' + nome

    def box(d, M):
        c = np.array(d.get('center', [0, 0, 0])); h = np.array(d.get('size', [1, 1, 1])) / 2
        cs = np.array([[sx, sy, sz] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]) * h + c
        P = cs @ M[:3, :3].T + M[:3, 3]
        F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
        T = P[np.array(F)]
        cc = P.mean(0); nr = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
        vira = ((T.mean(1) - cc) * nr).sum(1) < 0
        T[vira] = T[vira][:, [0, 2, 1]]
        return T

    # todos os colisores ativos (para o passo 2): caixa no mundo + triângulos sob demanda
    cols = []
    suspeitos = []   # (go, caminho, malha visual, malha col, códigos sem colisão própria)
    nobj = 0
    for go, cs in comp.items():
        if go not in tr_by_go:
            continue
        cam, ativo = cadeia(go)
        if not ativo:
            continue
        M = mundo(tr_by_go[go]['id'])
        T_col_obj = []
        nomes_col = []
        for d in cs.get(64, []) + cs.get(65, []):
            if not d.get('hab', True) or d.get('trig', False):
                continue
            if d['t'] == 65:
                Tc = box(d, M); nm = 'Box'
            else:
                Tc, nm = tris(d.get('mesh'), M)
                if Tc is None:
                    continue
            if reg and (Tc[..., 0].max() < reg[0] or Tc[..., 0].min() > reg[1] or Tc[..., 2].max() < reg[2] or Tc[..., 2].min() > reg[3]):
                continue
            cols.append((Tc[..., 0].min(), Tc[..., 0].max(), Tc[..., 2].min(), Tc[..., 2].max(), go, d['id'], cam, nm))
            T_col_obj.append(Tc); nomes_col.append(nm)
        mfs = cs.get(33, []); mrs = cs.get(23, [])
        if not T_col_obj or not mfs or not mrs or not mrs[0].get('hab', True):
            continue
        Tv, nv = tris(mfs[0].get('mesh'), M)
        if Tv is None:
            continue
        if reg and (Tv[..., 0].max() < reg[0] or Tv[..., 0].min() > reg[1] or Tv[..., 2].max() < reg[2] or Tv[..., 2].min() > reg[3]):
            continue
        # mesma malha no visual e no colisor -> coberto por construção
        if any(nm == nv for nm in nomes_col):
            continue
        nobj += 1
        cv = np.unique(rasterizar(Tv, 0.9))
        if len(cv) == 0:
            continue
        cc = np.unique(viz(np.concatenate([rasterizar(t, 0.5) for t in T_col_obj])))
        falta = cv[~np.isin(cv, cc)]
        if len(falta):
            suspeitos.append((go, cam, nv, ' + '.join(sorted(set(nomes_col)))[-120:], falta))
        if nobj % 200 == 0:
            import cena_chao; cena_chao._cache_malha.clear()
        if nobj % 500 == 0:
            print('objetos com visual≠colisor conferidos:', nobj, '| suspeitos', len(suspeitos), flush=True)
    print('PASSO 1: objetos com visual e colisor de malhas diferentes:', nobj, '| com chão desenhado sem colisão própria:', len(suspeitos), flush=True)

    # passo 2: confere cada suspeito contra todos os colisores que cobrem a caixa dele
    cols_arr = np.array([(c[0], c[1], c[2], c[3]) for c in cols]) if cols else np.zeros((0, 4))
    cache_col = {}
    furos = []
    for go, cam, nv, nc, falta in suspeitos:
        x, z, y = dec(falta)
        bx0, bx1, bz0, bz1 = x.min() - 0.5, x.max() + 0.5, z.min() - 0.5, z.max() + 0.5
        sel = np.where((cols_arr[:, 1] >= bx0) & (cols_arr[:, 0] <= bx1) & (cols_arr[:, 3] >= bz0) & (cols_arr[:, 2] <= bz1))[0]
        cob = np.zeros(len(falta), bool)
        for k in sel:
            c = cols[k]
            if c[4] == go:
                continue
            key = (c[4], c[5])
            if key not in cache_col:
                d = docs[c[5]]; M = mundo(tr_by_go[c[4]]['id'])
                Tc = box(d, M) if d['t'] == 65 else tris(d.get('mesh'), M)[0]
                cache_col[key] = np.unique(viz(rasterizar(Tc, 0.5))) if Tc is not None else np.zeros(0, np.int64)
                if len(cache_col) > 4000:
                    cache_col.clear()
            cob |= np.isin(falta, cache_col.get(key, np.zeros(0, np.int64)))
            if cob.all():
                break
        resto = falta[~cob]
        if len(resto) * PASSO * PASSO >= AREA_MIN:
            furos.append((len(resto) * PASSO * PASSO, cam, nv, nc, resto))
    furos.sort(key=lambda f: -f[0])
    with open(saida, 'w', encoding='utf-8') as f:
        f.write('L03 pares.py — cena %s%s\n' % (cena, (' região %s' % (reg,)) if reg else ' (MAPA INTEIRO)'))
        f.write('objetos com visual e colisor de malhas diferentes: %d; suspeitos no passo 1: %d; FUROS (≥ %.0f m², sem colisor nenhum na altura do chão desenhado): %d, %.1f m² no total\n'
                % (nobj, len(suspeitos), AREA_MIN, len(furos), sum(a for a, *_ in furos)))
        f.write('área m² | objeto | malha visual | malha de colisão | caixa x z | altura y | exemplo\n')
        for a, cam, nv, nc, resto in furos:
            x, z, y = dec(resto)
            f.write('%7.1f | %s | %s | %s | x %.1f..%.1f z %.1f..%.1f | y %.2f..%.2f | (%.1f; %.2f; %.1f)\n' % (
                a, cam, nv[-90:], nc, x.min(), x.max(), z.min(), z.max(), y.min(), y.max(), x[len(x) // 2], y[len(x) // 2], z[len(x) // 2]))
    pickle.dump(furos, open(saida.replace('.txt', '.pkl'), 'wb'))
    print('FUROS:', len(furos), '%.1f m²' % sum(a for a, *_ in furos), '->', saida)


if __name__ == '__main__':
    main()
