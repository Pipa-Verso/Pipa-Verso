"""L03 (02/12/2026) — varredura do MAPA INTEIRO: todo chão VISÍVEL × toda COLISÃO, lidos do disco (sem Unity).

Mesma regra do sonda.py + furos.py, mas numa passada só para a cena inteira e rasterização vetorizada (o furos.py, triângulo a
triângulo em Python, levaria horas no mapa todo):
  - chão visível: MeshFilter com MeshRenderer ligado, objeto ativo, face com ny > 0,9; tira folhagem/fio/varal/caixa d'água/
    poste/toldo/antena/placa/planta (mesmo filtro do furos.py) e a camada 15;
  - colisão: MeshCollider/BoxCollider ligados, não-trigger, objeto ativo, face com ny > 0,5;
  - grade de PASSO m; em cada ponto vale a face visível MAIS ALTA; FURO = nenhuma colisão a até ±TOL dela.
Saída: <saida>.txt (furos agrupados por objeto visível, com área, caixa, altura e onde cai) e <saida>.pkl.

Uso: python mapa.py <raiz Assets> <cena.unity> <saida_sem_ext> [passo]
"""
import os, re, sys, pickle
from collections import defaultdict
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sonda import ler, indice, quat_mat, ler_malha  # noqa

TOL = 0.25
FILTRO = re.compile(r'Folha|Tronco|arvore|Fios_|Ramal_|Varal|CaixaDagua|Guarnicao|Poste|Toldo|Antena|Placa|Planta|Copa')
CHUNK = 8_000_000


def rasteriza(T, nymin, passo):
    """T (n,3,3) mundo -> (ix, iz, y) dos pontos da grade dentro das faces com ny > nymin (vetorizado, em blocos)."""
    T = T.astype(np.float64)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    ln = np.linalg.norm(n, axis=1)
    ok = ln > 1e-12
    ny = np.zeros(len(T)); ny[ok] = n[ok, 1] / ln[ok]
    T = T[ny > nymin]
    if len(T) == 0:
        return np.zeros(0, np.int32), np.zeros(0, np.int32), np.zeros(0, np.float32)
    ix0 = np.ceil(T[:, :, 0].min(1) / passo).astype(np.int64); ix1 = np.floor(T[:, :, 0].max(1) / passo).astype(np.int64)
    iz0 = np.ceil(T[:, :, 2].min(1) / passo).astype(np.int64); iz1 = np.floor(T[:, :, 2].max(1) / passo).astype(np.int64)
    w = np.maximum(ix1 - ix0 + 1, 0); h = np.maximum(iz1 - iz0 + 1, 0); cnt = w * h
    keep = cnt > 0
    T, ix0, iz0, w, cnt = T[keep], ix0[keep], iz0[keep], w[keep], cnt[keep]
    outx, outz, outy = [], [], []
    if len(T) == 0:
        return np.zeros(0, np.int32), np.zeros(0, np.int32), np.zeros(0, np.float32)
    cum = np.cumsum(cnt); start = 0
    while start < len(T):
        base = cum[start - 1] if start else 0
        end = int(np.searchsorted(cum, base + CHUNK, side='right'))
        end = max(end, start + 1)
        c = cnt[start:end]
        tid = np.repeat(np.arange(start, end), c)
        off = np.arange(c.sum()) - np.repeat(np.cumsum(c) - c, c)
        gx = ix0[tid] + off % w[tid]; gz = iz0[tid] + off // w[tid]
        px, pz = gx * passo, gz * passo
        a = T[tid, 0]; b = T[tid, 1]; cc = T[tid, 2]
        v0x, v0z = cc[:, 0] - a[:, 0], cc[:, 2] - a[:, 2]; v1x, v1z = b[:, 0] - a[:, 0], b[:, 2] - a[:, 2]
        v2x, v2z = px - a[:, 0], pz - a[:, 2]
        d00 = v0x * v0x + v0z * v0z; d01 = v0x * v1x + v0z * v1z; d11 = v1x * v1x + v1z * v1z
        d20 = v2x * v0x + v2z * v0z; d21 = v2x * v1x + v2z * v1z
        den = d00 * d11 - d01 * d01
        good = np.abs(den) > 1e-14
        den = np.where(good, den, 1.0)
        u = (d11 * d20 - d01 * d21) / den; v = (d00 * d21 - d01 * d20) / den
        m = good & (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6)
        y = a[:, 1] + u * (cc[:, 1] - a[:, 1]) + v * (b[:, 1] - a[:, 1])
        outx.append(gx[m].astype(np.int32)); outz.append(gz[m].astype(np.int32)); outy.append(y[m].astype(np.float32))
        start = end
    return np.concatenate(outx), np.concatenate(outz), np.concatenate(outy)


def lods_longe(cena):
    """ids dos MeshRenderer que estão num nível de LOD >= 1 de algum LODGroup da cena (só aparecem de longe: ninguém pisa neles;
    perto, quem aparece é o LOD0, com o colisor dele)."""
    out, dentro, nivel = set(), False, -1
    for line in open(cena, encoding='utf-8', errors='replace'):
        if line.startswith('--- '):
            dentro = line.startswith('--- !u!205 '); nivel = -1; continue
        if not dentro:
            continue
        s = line.strip()
        if s.startswith('- screenRelativeHeight:'):
            nivel += 1
        elif s.startswith('- renderer: {fileID:') and nivel >= 1:
            out.add(re.search(r'fileID: (-?\d+)', s).group(1))
    return out


def main():
    raiz, cena, saida = sys.argv[1], sys.argv[2], sys.argv[3]
    passo = float(sys.argv[4]) if len(sys.argv) > 4 else 0.25
    g = indice(raiz)
    docs = ler(cena)
    longe = lods_longe(cena)
    nlonge = 0
    print(os.path.basename(cena), len(docs), 'docs', flush=True)
    tr_by_go = {d['go']: d for d in docs.values() if d['t'] in (4, 224) and 'go' in d}
    comp_by_go = {}
    for d in docs.values():
        if 'go' in d and d['t'] in (23, 33):
            comp_by_go.setdefault(d['go'], {})[d['t']] = d
    wc, mcache = {}, {}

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
            return None, 'malha não lida: ' + str(mp or mf)
        k = (mp, mf[0])
        if k not in mcache:
            m = ler_malha(raiz + '/' + mp, mf[0])
            if m is None or len(m[1]) == 0:
                mcache[k] = None
            else:
                nome, pos, subs = m
                tt = np.concatenate([s for s in subs if len(s)]) if any(len(s) for s in subs) else np.zeros((0, 3), int)
                mcache[k] = (nome, pos, tt)
        c = mcache[k]
        if c is None:
            return None, None
        nome, pos, tt = c
        P = pos @ M[:3, :3].T + M[:3, 3]
        T = P[tt]
        if np.linalg.det(M[:3, :3]) < 0:
            T = T[:, [0, 2, 1]]
        return T, mp + ':' + nome

    itens = []
    VX, VZ, VY, VI = [], [], [], []
    CX, CZ, CY, CI = [], [], [], []
    avisos = 0
    for d in docs.values():
        if d['st'] or 'go' not in d or d['go'] not in tr_by_go or d['t'] not in (33, 64, 65):
            continue
        cam, ativo = cadeia(d['go'])
        if not ativo:
            continue
        M = mundo(tr_by_go[d['go']]['id'])
        if d['t'] == 33:
            mr = comp_by_go.get(d['go'], {}).get(23)
            if mr is None or not mr.get('hab', True):
                continue
            if docs[d['go']].get('layer') == 15:
                continue
            if mr['id'] in longe:
                nlonge += 1
                continue
            T, nome = tris(d.get('mesh'), M)
            if T is None:
                avisos += nome is not None
                continue
            if FILTRO.search(cam + nome):
                continue
            k = len(itens); itens.append(('vis', cam, nome))
            x, z, y = rasteriza(T, 0.9, passo)
            VX.append(x); VZ.append(z); VY.append(y); VI.append(np.full(len(x), k, np.int32))
        else:
            if not d.get('hab', True) or d.get('trig', False):
                continue
            if d['t'] == 65:
                c = np.array(d.get('center', [0, 0, 0])); hh = np.array(d.get('size', [1, 1, 1])) / 2
                cs = np.array([[sx, sy, sz] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]) * hh + c
                P = cs @ M[:3, :3].T + M[:3, 3]
                F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
                T = P[np.array(F)]
                cc = P.mean(0)
                nr = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
                vira = ((T.mean(1) - cc) * nr).sum(1) < 0
                T[vira] = T[vira][:, [0, 2, 1]]
                nome = 'Box'
            else:
                T, nome = tris(d.get('mesh'), M)
                if T is None:
                    avisos += nome is not None
                    continue
            k = len(itens); itens.append(('col', cam, nome))
            # face de colisão de um lado só (MeshCollider é one-sided): só a que olha para cima segura o pé
            x, z, y = rasteriza(T, 0.5, passo)
            CX.append(x); CZ.append(z); CY.append(y); CI.append(np.full(len(x), k, np.int32))
        if len(itens) % 5000 == 0:
            print('itens', len(itens), flush=True)
    VX, VZ, VY, VI = map(np.concatenate, (VX, VZ, VY, VI)); CX, CZ, CY, CI = map(np.concatenate, (CX, CZ, CY, CI))
    print('itens %d | pontos visíveis %d | pontos de colisão %d | avisos (malha .glb/não lida) %d | renderers de LOD>=1 fora: %d de %d' % (len(itens), len(VX), len(CX), avisos, nlonge, len(longe)), flush=True)
    # face visível mais alta por célula
    cel = (VX.astype(np.int64) + 1_000_000) * 4_000_000 + (VZ.astype(np.int64) + 1_000_000)
    del VX, VZ
    o = np.lexsort((-VY, cel)); cel, VY, VI = cel[o], VY[o], VI[o]
    pri = np.ones(len(cel), bool); pri[1:] = cel[1:] != cel[:-1]
    vc, vy, vi = cel[pri], VY[pri].astype(np.float64), VI[pri]
    del cel, VY, VI, o, pri
    # colisão: chave inteira (posição da célula entre as células de colisão, altura em cm) -> uma busca vetorizada
    ccel = (CX.astype(np.int64) + 1_000_000) * 4_000_000 + (CZ.astype(np.int64) + 1_000_000)
    del CX, CZ
    uc, rc = np.unique(ccel, return_inverse=True)
    del ccel
    S = 1_000_000
    kc = rc.astype(np.int64) * S + np.clip(np.round((CY.astype(np.float64) + 2000) * 100), 0, S - 1).astype(np.int64)
    o = np.argsort(kc, kind='stable'); kc, CI, CY = kc[o], CI[o], CY[o]
    del rc, o
    rv = np.searchsorted(uc, vc); tem = (rv < len(uc)) & (uc[np.minimum(rv, len(uc) - 1)] == vc)
    klo = rv.astype(np.int64) * S + np.clip(np.round((vy - TOL + 2000) * 100), 0, S - 1).astype(np.int64)
    khi = rv.astype(np.int64) * S + np.clip(np.round((vy + TOL + 2000) * 100), 0, S - 1).astype(np.int64)
    p = np.searchsorted(kc, klo, 'left')
    pc = np.minimum(p, len(kc) - 1)
    coberto = tem & (p < len(kc)) & (kc[pc] <= khi)
    furo = ~coberto
    # onde cai: a colisão logo abaixo na mesma célula
    pa = p - 1; okc = tem & (pa >= 0) & (kc[np.maximum(pa, 0)] // S == rv)
    cai_y = np.where(okc, CY[np.maximum(pa, 0)], np.nan); cai_i = np.where(okc, CI[np.maximum(pa, 0)], -1)
    a_cel = passo * passo
    print('células com chão visível %d (%.0f m²) | FUROS %d (%.1f m²)' % (len(vc), len(vc) * a_cel, furo.sum(), furo.sum() * a_cel), flush=True)
    por = defaultdict(list)
    for j in np.where(furo)[0]:
        por[int(vi[j])].append(j)
    xs = (vc // 4_000_000 - 1_000_000) * passo; zs = (vc % 4_000_000 - 1_000_000) * passo
    linhas = []
    for k, js in sorted(por.items(), key=lambda kv: -len(kv[1])):
        js = np.array(js)
        cai = [itens[int(cai_i[j])][1] if cai_i[j] >= 0 else 'NADA' for j in js]
        from collections import Counter
        cm = Counter(cai).most_common(1)[0]
        q = vy[js] - np.nan_to_num(cai_y[js], nan=-9999)
        linhas.append('%7.2f\t%s\t%s\tx %.1f..%.1f z %.1f..%.1f\ty %.2f..%.2f\tqueda máx %.2f\tcai em %s (%d)' % (
            len(js) * a_cel, itens[k][1], itens[k][2][-80:], xs[js].min(), xs[js].max(), zs[js].min(), zs[js].max(),
            vy[js].min(), vy[js].max(), min(q.max(), 9999), cm[0][-90:], cm[1]))
    with open(saida + '.txt', 'w', encoding='utf-8') as f:
        f.write('L03 mapa.py — %s — passo %.2f m, TOL ±%.2f m\n' % (cena, passo, TOL))
        f.write('itens %d; células com chão visível %d (%.0f m²); FUROS %d células = %.2f m² em %d objetos visíveis\n' % (
            len(itens), len(vc), len(vc) * a_cel, furo.sum(), furo.sum() * a_cel, len(por)))
        f.write('área m²\tobjeto visível\tmalha\tcaixa\taltura\tqueda\tonde cai\n')
        f.write('\n'.join(linhas) + '\n')
    pickle.dump({'itens': itens, 'vc': vc, 'vy': vy, 'vi': vi, 'furo': furo, 'cai_y': cai_y, 'cai_i': cai_i, 'passo': passo},
                open(saida + '.pkl', 'wb'))
    print('-> %s.txt (%d objetos com furo)' % (saida, len(por)))


if __name__ == '__main__':
    main()
