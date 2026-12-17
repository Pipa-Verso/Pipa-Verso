"""L03 (01/12/2026) — buracos de COLISÃO no chão, lidos do disco (sem Unity).

Para as cenas dadas, numa região (x0 x1 z0 z1), junta:
  - CHÃO VISÍVEL: MeshFilter+MeshRenderer ativos (face para cima, ny > 0,7);
  - CHÃO DE COLISÃO: MeshCollider/BoxCollider ativos, não-trigger (face para cima, ny > 0,5).
Numa grade de PASSO m, para cada ponto: a face visível MAIS ALTA e se existe colisão a até TOL m dela.
FURO = há chão visível em cima e a colisão mais próxima abaixo dele está a mais de TOL (o jogador atravessa).

Uso: python sonda.py <raiz Assets> <saida.pkl> <x0> <x1> <z0> <z1> <cena1.unity> [cena2 ...]
"""
import os, re, sys, json, pickle
import numpy as np
sys.path.insert(0, 'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo')
from cena_chao import quat_mat, ler_malha  # noqa

PASSO, TOL = 0.5, 0.25
re_head = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?')
re_v3 = re.compile(r'\{x: ([-\d.eE+]+), y: ([-\d.eE+]+), z: ([-\d.eE+]+)(?:, w: ([-\d.eE+]+))?\}')
AQUI = os.path.dirname(os.path.abspath(__file__))


def indice(raiz):
    cache = os.path.join(AQUI, 'guid_' + ('web' if 'Web' in raiz else 'proj') + '.json')
    if os.path.exists(cache):
        return json.load(open(cache, encoding='utf-8'))
    rx = re.compile(rb'guid: ([0-9a-f]{32})')
    s = {}
    for d, _, fs in os.walk(raiz):
        for f in fs:
            if f.endswith('.meta'):
                p = os.path.join(d, f)
                try:
                    m = rx.search(open(p, 'rb').read(400))
                    if m:
                        s[m.group(1).decode()] = os.path.relpath(p[:-5], raiz).replace('\\', '/')
                except OSError:
                    pass
    json.dump(s, open(cache, 'w', encoding='utf-8'))
    return s


def ler(cena):
    docs, cur = {}, None
    for line in open(cena, encoding='utf-8', errors='replace'):
        m = re_head.match(line)
        if m:
            cur = {'t': int(m.group(1)), 'id': m.group(2), 'st': bool(m.group(3))}
            docs[cur['id']] = cur
            continue
        if cur is None:
            continue
        s = line.strip()
        if s.startswith('m_Name:'):
            cur['name'] = s[7:].strip()
        elif s.startswith('m_GameObject:'):
            cur['go'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif s.startswith('m_Father:'):
            cur['father'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif s.startswith('m_Mesh:'):
            fm = re.search(r'fileID: (-?\d+)(?:, guid: (\w+))?', s)
            cur['mesh'] = (fm.group(1), fm.group(2))
        elif s.startswith('m_Layer:'):
            cur['layer'] = int(s[8:])
        elif s.startswith('m_IsActive:'):
            cur['ativo'] = s.endswith('1')
        elif s.startswith('m_Enabled:'):
            cur['hab'] = s.endswith('1')
        elif s.startswith('m_IsTrigger:'):
            cur['trig'] = s.endswith('1')
        elif s.startswith('m_Convex:'):
            cur['convex'] = s.endswith('1')
        elif s.startswith('m_LocalPosition:'):
            cur['pos'] = [float(x) for x in re_v3.search(s).groups()[:3]]
        elif s.startswith('m_LocalRotation:'):
            cur['rot'] = [float(x) for x in re_v3.search(s).groups()]
        elif s.startswith('m_LocalScale:'):
            cur['esc'] = [float(x) for x in re_v3.search(s).groups()[:3]]
        elif s.startswith('m_Size:') and re_v3.search(s):
            cur['size'] = [float(x) for x in re_v3.search(s).groups()[:3]]
        elif s.startswith('m_Center:') and re_v3.search(s):
            cur.setdefault('center', [float(x) for x in re_v3.search(s).groups()[:3]])
    return docs


def main():
    raiz, saida = sys.argv[1], sys.argv[2]
    X0, X1, Z0, Z1 = map(float, sys.argv[3:7])
    cenas = sys.argv[7:]
    g = indice(raiz)
    res = {'reg': (X0, X1, Z0, Z1), 'itens': [], 'avisos': []}
    for cena in cenas:
        docs = ler(cena)
        tr_by_go = {d['go']: d for d in docs.values() if d['t'] in (4, 224) and 'go' in d}
        comp_by_go = {}
        for d in docs.values():
            if 'go' in d and d['t'] in (23, 33):
                comp_by_go.setdefault(d['go'], {})[d['t']] = d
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

        def tris_malha(mf, M, cam):
            mp = g.get(mf[1]) if mf and mf[1] else None
            if mp is None or not mp.endswith('.asset'):
                o = M[:3, 3]
                if X0 - 80 < o[0] < X1 + 80 and Z0 - 80 < o[2] < Z1 + 80:
                    res['avisos'].append((os.path.basename(cena), cam, 'malha não lida: ' + str(mp or mf)))
                return None, None
            m = ler_malha(raiz + '/' + mp, mf[0])
            if m is None or len(m[1]) == 0:
                return None, None
            nome, pos, subs = m
            P = pos @ M[:3, :3].T + M[:3, 3]
            if not (P[:, 0].max() >= X0 and P[:, 0].min() <= X1 and P[:, 2].max() >= Z0 and P[:, 2].min() <= Z1):
                return None, None
            tris = np.concatenate([s for s in subs if len(s)]) if any(len(s) for s in subs) else np.zeros((0, 3), int)
            T = P[tris]
            if np.linalg.det(M[:3, :3]) < 0:
                T = T[:, [0, 2, 1]]
            return T, mp + ':' + nome

        nst = sum(1 for d in docs.values() if d['t'] == 1001)
        print(os.path.basename(cena), len(docs), 'docs;', nst, 'PrefabInstances', flush=True)
        for d in docs.values():
            if d['st'] or 'go' not in d or d['go'] not in tr_by_go:
                continue
            if d['t'] in (64, 65):
                kind = 'col'
            elif d['t'] == 33:
                kind = 'vis'
            else:
                continue
            M = mundo(tr_by_go[d['go']]['id'])
            cam, ativo = cadeia(d['go'])
            if kind == 'vis':
                mr = comp_by_go.get(d['go'], {}).get(23)
                if mr is None or not mr.get('hab', True):
                    continue
                T, nome = tris_malha(d.get('mesh'), M, cam)
            elif d['t'] == 65:
                c = np.array(d.get('center', [0, 0, 0])); h = np.array(d.get('size', [1, 1, 1])) / 2
                cs = np.array([[sx, sy, sz] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]) * h + c
                P = cs @ M[:3, :3].T + M[:3, 3]
                F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
                T = P[np.array(F)]
                cc = P.mean(0)
                nr = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
                vira = ((T.mean(1) - cc) * nr).sum(1) < 0
                T[vira] = T[vira][:, [0, 2, 1]]
                nome = 'Box'
            else:
                T, nome = tris_malha(d.get('mesh'), M, cam)
            if T is None or len(T) == 0:
                continue
            sel = (T[..., 0].max(1) >= X0) & (T[..., 0].min(1) <= X1) & (T[..., 2].max(1) >= Z0) & (T[..., 2].min(1) <= Z1)
            T = T[sel]
            if len(T) == 0:
                continue
            res['itens'].append({'cena': os.path.basename(cena), 'kind': kind, 'cam': cam, 'malha': nome, 'tri': T.astype(np.float32),
                                 'layer': docs[d['go']].get('layer'), 'ativo': ativo and d.get('hab', True), 'trig': d.get('trig', False),
                                 'convex': d.get('convex', False)})
    pickle.dump(res, open(saida, 'wb'))
    nv = sum(1 for i in res['itens'] if i['kind'] == 'vis'); nc = sum(1 for i in res['itens'] if i['kind'] == 'col')
    print('itens: visíveis', nv, '| colisores', nc, '| avisos', len(res['avisos']))


if __name__ == '__main__':
    main()
