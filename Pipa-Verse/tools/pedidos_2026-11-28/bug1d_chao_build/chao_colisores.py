"""bug1d (28/11): chão de colisão em volta da calçada da G131 (Vila), lido do disco sem Unity.

Para cada cena dada: acha MeshCollider/BoxCollider (fora de prefab, que a cópia desfez) cuja caixa no mundo cobre a região,
monta os triângulos no mundo e, numa grade de 0,5 m, diz se há face voltada para cima (ny > 0,5) com y entre -0,5 e 0,6.

Uso: python chao_colisores.py <raiz Assets> <saida.pkl> <cena1.unity> [cena2 ...]
"""
import os, re, sys, json, pickle
import numpy as np
sys.path.insert(0, 'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo')
from cena_chao import quat_mat, ler_malha  # noqa

X0, X1, Z0, Z1 = -45.0, -20.0, 45.0, 70.0
re_head = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?')
re_v3 = re.compile(r'\{x: ([-\d.eE+]+), y: ([-\d.eE+]+), z: ([-\d.eE+]+)(?:, w: ([-\d.eE+]+))?\}')


def indice(raiz, cache):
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
    cenas = sys.argv[3:]
    g = indice(raiz, os.path.join(os.path.dirname(saida), 'guid_' + ('web' if 'Web' in raiz else 'proj') + '.json'))
    xs = np.arange(X0, X1 + 1e-6, 0.5); zs = np.arange(Z0, Z1 + 1e-6, 0.5)
    GX, GZ = np.meshgrid(xs, zs, indexing='ij')
    pts = np.stack([GX.ravel(), GZ.ravel()], 1)
    res = {'pts': pts, 'cols': []}
    for cena in cenas:
        docs = ler(cena)
        tr_by_go = {d['go']: d for d in docs.values() if d['t'] in (4, 224) and 'go' in d}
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

        npi = sum(1 for d in docs.values() if d['t'] == 1001)
        print(cena, len(docs), 'docs;', npi, 'PrefabInstances')
        for d in docs.values():
            if d['t'] not in (64, 65) or d['st'] or 'go' not in d or d['go'] not in tr_by_go:
                continue
            M = mundo(tr_by_go[d['go']]['id'])
            if d['t'] == 65:
                c = np.array(d.get('center', [0, 0, 0])); h = np.array(d.get('size', [1, 1, 1])) / 2
                cs = np.array([[sx, sy, sz] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]) * h + c
                P = cs @ M[:3, :3].T + M[:3, 3]
                # 12 triângulos com normal para fora (ordem de Unity = esquerda; testamos pelos dois lados abaixo)
                F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
                T = P[np.array(F)]
                malha = 'Box'
                # normal pra fora: do centro da caixa para o centro da face
                cc = P.mean(0)
                nr = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
                vira = ((T.mean(1) - cc) * nr).sum(1) < 0
                T[vira] = T[vira][:, [0, 2, 1]]
            else:
                mf = d.get('mesh')
                if not mf or not mf[1]:
                    res['cols'].append({'cena': os.path.basename(cena), 'cam': cadeia(d['go'])[0], 'malha': 'SEM MALHA', 'tri': None}); continue
                mp = g.get(mf[1])
                if mp is None or not mp.endswith('.asset'):
                    # caixa só pela posição: avisa se a origem está perto
                    o = M[:3, 3]
                    if X0 - 60 < o[0] < X1 + 60 and Z0 - 60 < o[2] < Z1 + 60:
                        res['cols'].append({'cena': os.path.basename(cena), 'cam': cadeia(d['go'])[0], 'malha': 'NAO_LIDA:%s' % (mp or mf[1]), 'tri': None,
                                            'layer': docs[d['go']].get('layer')})
                    continue
                m = ler_malha(raiz + '/' + mp, mf[0])
                if m is None:
                    res['cols'].append({'cena': os.path.basename(cena), 'cam': cadeia(d['go'])[0], 'malha': 'MALHA_NAO_ACHADA:' + mp, 'tri': None}); continue
                nome, pos, subs = m
                P = pos @ M[:3, :3].T + M[:3, 3]
                if len(P) == 0:
                    res['cols'].append({'cena': os.path.basename(cena), 'cam': cadeia(d['go'])[0], 'malha': 'MALHA_VAZIA:' + mp, 'tri': None}) if X0-60 < M[0,3] < X1+60 and Z0-60 < M[2,3] < Z1+60 else None
                    continue
                if not (P[:, 0].max() >= X0 and P[:, 0].min() <= X1 and P[:, 2].max() >= Z0 and P[:, 2].min() <= Z1):
                    continue
                tris = np.concatenate([s for s in subs if len(s)]) if any(len(s) for s in subs) else np.zeros((0, 3), int)
                T = P[tris]
                if np.linalg.det(M[:3, :3]) < 0:
                    T = T[:, [0, 2, 1]]
                malha = mp + ':' + nome
            if not (T[..., 0].max() >= X0 and T[..., 0].min() <= X1 and T[..., 2].max() >= Z0 and T[..., 2].min() <= Z1):
                continue
            cam, ativo = cadeia(d['go'])
            res['cols'].append({'cena': os.path.basename(cena), 'cam': cam, 'malha': malha, 'tri': T.astype(np.float32),
                                'layer': docs[d['go']].get('layer'), 'ativo': ativo and d.get('hab', True), 'trig': d.get('trig', False),
                                'convex': d.get('convex', False), 'tipo': 'Box' if d['t'] == 65 else 'Mesh', 'M': M})
    pickle.dump(res, open(saida, 'wb'))
    for c in res['cols']:
        print(' ', c['cena'], c.get('tipo'), 'L%s' % c.get('layer'), 'ativo' if c.get('ativo') else 'INATIVO', 'TRIG' if c.get('trig') else '',
              c['cam'][-90:], '|', c['malha'][-70:], '' if c['tri'] is None else len(c['tri']))


if __name__ == '__main__':
    main()
