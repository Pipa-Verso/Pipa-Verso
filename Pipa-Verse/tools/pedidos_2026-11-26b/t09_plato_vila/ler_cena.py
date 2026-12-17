# t09 (26/11/2026): lê uma cena .unity (YAML) do disco e monta a árvore de objetos com a matriz de mundo.
# Uso: python -I ler_cena.py <cena.unity> <saida.pkl>
import sys, re, pickle
import numpy as np

def quat_mat(x, y, z, w):
    return np.array([
        [1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
        [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
        [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])

re_doc = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?')
re_vec = re.compile(r'\{x: ([-\deE.+]+), y: ([-\deE.+]+), z: ([-\deE.+]+)(?:, w: ([-\deE.+]+))?\}')
re_ref = re.compile(r'\{fileID: (-?\d+)(?:, guid: ([0-9a-f]+), type: \d+)?\}')

def ler(caminho):
    docs = {}
    cur = None
    with open(caminho, encoding='utf-8', errors='replace') as f:
        for ln in f:
            if ln.startswith('--- '):
                m = re_doc.match(ln)
                cur = {'t': int(m.group(1)), 'id': int(m.group(2)), 'stripped': bool(m.group(3)), 'L': []}
                docs[cur['id']] = cur
                continue
            if cur is not None and cur["t"] in (1, 4, 33, 23, 1001, 205, 64, 65):
                cur['L'].append(ln.rstrip('\n'))
    return docs

def campo(L, nome):
    p = '  ' + nome + ':'
    for l in L:
        if l.startswith(p):
            return l[len(p):].strip()
    return None

def main():
    docs = ler(sys.argv[1])
    gos, trs, mfs, mrs, pis = {}, {}, {}, {}, {}
    for d in docs.values():
        L = d['L']; t = d['t']
        if t == 1:
            comps = [int(re_ref.search(l).group(1)) for l in L if l.startswith('  - component:')]
            pi = re_ref.search(campo(L, 'm_PrefabInstance') or '{fileID: 0}')
            gos[d['id']] = {'nome': campo(L, 'm_Name'), 'ativo': campo(L, 'm_IsActive') == '1', 'comps': comps,
                            'camada': int(campo(L, 'm_Layer') or 0), 'stripped': d['stripped'],
                            'pi': int(pi.group(1)) if pi else 0}
        elif t == 4:
            if d['stripped']:
                pi = re_ref.search(campo(L, 'm_PrefabInstance') or '{fileID: 0}')
                trs[d['id']] = {'stripped': True, 'pi': int(pi.group(1))}
                continue
            r = re_vec.search(campo(L, 'm_LocalRotation')); p = re_vec.search(campo(L, 'm_LocalPosition')); s = re_vec.search(campo(L, 'm_LocalScale'))
            go = re_ref.search(campo(L, 'm_GameObject')); pa = re_ref.search(campo(L, 'm_Father'))
            pi = re_ref.search(campo(L, 'm_PrefabInstance') or '{fileID: 0}')
            trs[d['id']] = {'go': int(go.group(1)), 'pai': int(pa.group(1)),
                            'r': tuple(float(r.group(i)) for i in range(1, 5)), 'p': tuple(float(p.group(i)) for i in range(1, 4)),
                            's': tuple(float(s.group(i)) for i in range(1, 4)), 'stripped': False, 'pi': int(pi.group(1)) if pi else 0}
        elif t == 33:
            go = re_ref.search(campo(L, 'm_GameObject') or '{fileID: 0}'); me = re_ref.search(campo(L, 'm_Mesh') or '{fileID: 0}')
            if go: mfs[int(go.group(1))] = (int(me.group(1)), me.group(2))
        elif t == 23:
            go = re_ref.search(campo(L, 'm_GameObject') or '{fileID: 0}')
            mats = []; dentro = False
            for l in L:
                if l.startswith('  m_Materials:'): dentro = True; continue
                if dentro:
                    if l.startswith('  - '):
                        m = re_ref.search(l); mats.append((int(m.group(1)), m.group(2)))
                    else: dentro = False
            if go: mrs[int(go.group(1))] = {'mats': mats, 'en': campo(L, 'm_Enabled') == '1'}
        elif t == 1001:
            src = re_ref.search(campo(L, 'm_SourcePrefab') or '{fileID: 0}')
            pai = None; mods = []
            for i, l in enumerate(L):
                if l.startswith('    m_TransformParent:'):
                    pai = int(re_ref.search(l).group(1))
                if l.startswith('    - target:'):
                    tg = re_ref.search(l); prop = L[i+1].split('propertyPath:')[1].strip(); val = L[i+2].split('value:', 1)[1].strip()
                    mods.append((int(tg.group(1)), tg.group(2), prop, val))
            pis[d['id']] = {'src': src.group(2) if src else None, 'pai': pai, 'mods': mods}
    out = {'gos': gos, 'trs': trs, 'mfs': mfs, 'mrs': mrs, 'pis': pis}
    with open(sys.argv[2], 'wb') as f:
        pickle.dump(out, f)
    print('gos', len(gos), 'trs', len(trs), 'mfs', len(mfs), 'mrs', len(mrs), 'pis', len(pis))

if __name__ == '__main__':
    main()
