"""T06/T07 (26/11): lê a cena fonte ReeloCity.unity em texto (sem Unity) e monta, para cada renderer cuja malha é um .asset
do Unity, as faces de chão (normal para cima em coordenadas do mundo), com a matriz do mundo calculada pela cadeia de
Transforms. Grava um .npz por renderer/submalha num pickle único para o detector de sobreposição (sobrepostos.py).

Uso: python cena_chao.py <cena.unity> <guids.json> <saida.pkl>
"""
import re, sys, json, struct, pickle, os, math
import numpy as np

RAIZ = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/'
re_head = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?')
re_v3 = re.compile(r'\{x: ([-\d.eE+]+), y: ([-\d.eE+]+), z: ([-\d.eE+]+)(?:, w: ([-\d.eE+]+))?\}')


def ler_cena(cena):
    docs = {}
    cur = None
    with open(cena, encoding='utf-8', errors='replace') as f:
        for line in f:
            m = re_head.match(line)
            if m:
                cur = {'t': int(m.group(1)), 'id': m.group(2), 'mats': [], 'linha': None, 'stripped': bool(m.group(3))}
                docs[cur['id']] = cur
                cur['_inmats'] = False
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
            elif s.startswith('m_PrefabInstance:'):
                cur['pi'] = re.search(r'fileID: (-?\d+)', s).group(1)
            elif s.startswith('m_Mesh:'):
                fm = re.search(r'fileID: (-?\d+)(?:, guid: (\w+))?', s)
                cur['mesh'] = (fm.group(1), fm.group(2))
            elif s.startswith('m_Materials:'):
                cur['_inmats'] = True
            elif cur.get('_inmats'):
                if s.startswith('- {fileID'):
                    g = re.search(r'guid: (\w+)', s)
                    cur['mats'].append(g.group(1) if g else '0')
                else:
                    cur['_inmats'] = False
            if s.startswith('m_LocalPosition:'):
                cur['pos'] = [float(x) for x in re_v3.search(s).groups()[:3]]
            elif s.startswith('m_LocalRotation:'):
                cur['rot'] = [float(x) for x in re_v3.search(s).groups()]
            elif s.startswith('m_LocalScale:'):
                cur['esc'] = [float(x) for x in re_v3.search(s).groups()[:3]]
            elif s.startswith('m_IsActive:'):
                cur['ativo'] = s.endswith('1')
            elif s.startswith('m_Enabled:'):
                cur['hab'] = s.endswith('1')
    return docs


def quat_mat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def trs(t):
    M = np.eye(4)
    M[:3, :3] = quat_mat(t.get('rot', [0, 0, 0, 1])) * np.array(t.get('esc', [1, 1, 1]))
    M[:3, 3] = t.get('pos', [0, 0, 0])
    return M


_cache_malha = {}


def ler_malha(path, file_id):
    chave = (path, file_id)
    if chave in _cache_malha:
        return _cache_malha[chave]
    t = open(path, encoding='utf-8', errors='replace').read()
    partes = re.split(r'\n(?=--- !u!)', t)
    d = None
    for p in partes:
        m = re.match(r'--- !u!43 &(-?\d+)', p)
        if m and (m.group(1) == file_id or len([q for q in partes if q.startswith('--- !u!43')]) == 1):
            d = p
            break
    if d is None:
        _cache_malha[chave] = None
        return None
    nome = re.search(r'm_Name: (.*)', d).group(1)
    subs = [(int(a), int(b), int(c)) for a, b, c in re.findall(
        r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: \d+\s+baseVertex: (\d+)', d)]
    ibh = re.search(r'm_IndexBuffer: ([0-9a-f]*)', d).group(1)
    ib = bytes.fromhex(ibh)
    fmt32 = re.search(r'm_IndexFormat: (\d)', d).group(1) == '1'
    vd = d[d.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    chans = [(int(a), int(b), int(c), int(e)) for a, b, c, e in
             re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)]
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    size = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
    s0 = [(o, f, dm & 15) for st, o, f, dm in chans if st == 0 and (dm & 15) > 0]
    stride = max(o + size[f] * dm for o, f, dm in s0)
    pc = chans[0]
    assert pc[2] == 0 and (pc[3] & 15) == 3 and pc[0] == 0, 'posição fora do padrão em %s' % path
    arr = np.frombuffer(data[:n * stride], dtype=np.uint8).reshape(n, stride)
    pos = arr[:, pc[1]:pc[1] + 12].copy().view('<f4').reshape(n, 3).astype(np.float64)
    idx = np.frombuffer(ib, dtype='<u4' if fmt32 else '<u2').astype(np.int64)
    bpi = 4 if fmt32 else 2
    sub_tris = []
    for fb, ic, bv in subs:
        if ic == 0:
            sub_tris.append(np.zeros((0, 3), np.int64))
            continue
        a = idx[fb // bpi: fb // bpi + ic] + bv
        sub_tris.append(a[:len(a) // 3 * 3].reshape(-1, 3))
    r = (nome, pos, sub_tris)
    _cache_malha[chave] = r
    return r


def main():
    cena, gj, saida = sys.argv[1:4]
    g = json.load(open(gj))
    docs = ler_cena(cena)
    tr_by_go = {d['go']: d for d in docs.values() if d['t'] == 4 and 'go' in d}
    mf_by_go = {d['go']: d for d in docs.values() if d['t'] == 33 and 'go' in d}
    wcache = {}

    def mundo(tid):
        if tid in wcache:
            return wcache[tid]
        t = docs[tid]
        M = trs(t)
        f = t.get('father')
        if f and f != '0' and f in docs and docs[f]['t'] == 4:
            M = mundo(f) @ M
        wcache[tid] = M
        return M

    def caminho(go):
        nomes = []
        while go and go in docs:
            nomes.append(docs[go].get('name', '?'))
            t = tr_by_go.get(go)
            if not t or t.get('father') in (None, '0'):
                break
            go = docs.get(t['father'], {}).get('go')
        return '/'.join(reversed(nomes))

    def ativo_cadeia(go):
        while go and go in docs:
            if docs[go].get('ativo') is False:
                return False
            t = tr_by_go.get(go)
            if not t or t.get('father') in (None, '0'):
                break
            go = docs.get(t['father'], {}).get('go')
        return True

    out = []
    pulados = 0
    for d in docs.values():
        if d['t'] != 23 or 'go' not in d or d.get('stripped'):
            continue
        go = d['go']
        mf = mf_by_go.get(go)
        if not mf or not mf.get('mesh') or not mf['mesh'][1]:
            continue
        mp = g.get(mf['mesh'][1])
        if not mp or not mp.endswith('.asset'):
            pulados += 1
            continue
        tr = tr_by_go.get(go)
        if tr is None:
            continue
        try:
            malha = ler_malha(RAIZ + mp, mf['mesh'][0])
        except Exception as e:
            print('falha malha', mp, e)
            continue
        if malha is None:
            continue
        nome, pos, subs = malha
        M = mundo(tr['id'])
        P = pos @ M[:3, :3].T + M[:3, 3]
        det = np.linalg.det(M[:3, :3])
        for si, tris in enumerate(subs):
            if len(tris) == 0:
                continue
            a, b, c = P[tris[:, 0]], P[tris[:, 1]], P[tris[:, 2]]
            nrm = np.cross(b - a, c - a)
            if det < 0:
                nrm = -nrm
            ln = np.linalg.norm(nrm, axis=1)
            ok = ln > 1e-9
            ny = np.zeros(len(ln))
            ny[ok] = nrm[ok, 1] / ln[ok]
            sel = ny > 0.97
            if not sel.any():
                continue
            mat = d['mats'][si] if si < len(d['mats']) else (d['mats'][-1] if d['mats'] else '0')
            out.append({'go': go, 'caminho': caminho(go), 'malha': mp, 'malha_id': mf['mesh'][0], 'sub': si,
                        'mat': g.get(mat, mat), 'ativo': ativo_cadeia(go) and d.get('hab', True),
                        'tri': np.stack([a[sel], b[sel], c[sel]], 1).astype(np.float32),
                        'centro_obj': M[:3, 3].tolist()})
    pickle.dump(out, open(saida, 'wb'))
    print(len(out), 'pedaços de chão;', pulados, 'renderers com malha fora de .asset (glb/fbx) não lidos')


if __name__ == '__main__':
    main()
