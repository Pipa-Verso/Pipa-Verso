"""P03 (24/11/2026): leitura de malhas sem Unity — .asset (YAML do Unity), .glb/.gltf (glTF 2.0) e medidas de integridade.
Cada malha sai como dict(nome, pos=[(x,y,z)], subs=[[i0,i1,i2,...] por submalha], mats=[nome do material ou None], tf=matriz 4x4 do nó
no glTF (identidade no .asset)). As medidas valem por malha."""
import json, struct, re, math, os, collections
from ler_malha_yaml import ler as ler_yaml

def _mat_mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]

def _trs(n):
    if 'matrix' in n:
        m = n['matrix']; return [[m[c * 4 + r] for c in range(4)] for r in range(4)]
    t = n.get('translation', [0, 0, 0]); r = n.get('rotation', [0, 0, 0, 1]); s = n.get('scale', [1, 1, 1])
    x, y, z, w = r
    R = [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
         [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
         [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]
    return [[R[0][0] * s[0], R[0][1] * s[1], R[0][2] * s[2], t[0]], [R[1][0] * s[0], R[1][1] * s[1], R[1][2] * s[2], t[1]],
            [R[2][0] * s[0], R[2][1] * s[1], R[2][2] * s[2], t[2]], [0, 0, 0, 1]]

def ler_gltf(caminho):
    if caminho.lower().endswith('.glb'):
        d = open(caminho, 'rb').read()
        if d[:4] != b'glTF': return []
        off = 12; js = None; binc = b''
        while off < len(d):
            ln, tp = struct.unpack_from('<II', d, off); ch = d[off + 8: off + 8 + ln]; off += 8 + ln
            if tp == 0x4E4F534A: js = json.loads(ch)
            elif tp == 0x004E4942: binc = ch
        bufs = [binc]
    else:
        js = json.load(open(caminho, encoding='utf-8')); bufs = []
        for b in js.get('buffers', []):
            u = b.get('uri', '')
            p = os.path.join(os.path.dirname(caminho), u)
            bufs.append(open(p, 'rb').read() if os.path.exists(p) else b'')
    if js is None: return []
    comp = {5120: ('b', 1), 5121: ('B', 1), 5122: ('h', 2), 5123: ('H', 2), 5125: ('I', 4), 5126: ('f', 4)}
    ncomp = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
    def acc(i):
        a = js['accessors'][i]; bv = js['bufferViews'][a['bufferView']]; buf = bufs[bv.get('buffer', 0)]
        f, sz = comp[a['componentType']]; nc = ncomp[a['type']]; st = bv.get('byteStride', sz * nc)
        base = bv.get('byteOffset', 0) + a.get('byteOffset', 0); out = []
        for k in range(a['count']):
            v = struct.unpack_from('<' + f * nc, buf, base + k * st); out.append(v if nc > 1 else v[0])
        return out
    mats = [m.get('name', 'mat%d' % i) for i, m in enumerate(js.get('materials', []))]
    # matriz de cada nó (cena padrão)
    tfs = {}
    def andar(ni, M):
        n = js['nodes'][ni]; M2 = _mat_mul(M, _trs(n))
        if 'mesh' in n: tfs.setdefault(n['mesh'], []).append((n.get('name', ''), M2))
        for c in n.get('children', []): andar(c, M2)
    I = [[1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]]
    cenas = js.get('scenes', [{'nodes': list(range(len(js.get('nodes', []))))}])
    for r in cenas[js.get('scene', 0)].get('nodes', []): andar(r, I)
    out = []
    for mi, m in enumerate(js.get('meshes', [])):
        pos = []; subs = []; ms = []
        for pr in m.get('primitives', []):
            if pr.get('mode', 4) != 4 or 'POSITION' not in pr['attributes']: continue
            P = acc(pr['attributes']['POSITION']); base = len(pos); pos += P
            idx = acc(pr['indices']) if 'indices' in pr else list(range(len(P)))
            subs.append([base + i for i in idx]); ms.append(mats[pr['material']] if 'material' in pr and pr['material'] < len(mats) else None)
        for (nome, M) in tfs.get(mi, [('', I)]):
            out.append(dict(nome=nome or m.get('name', 'mesh%d' % mi), pos=pos, subs=subs, mats=ms, tf=M))
    return out

def ler(caminho):
    ext = caminho.lower().rsplit('.', 1)[-1]
    if ext == 'asset':
        r = []
        for m in ler_yaml(caminho):
            ib = m['idx']; subs = []
            for fb, ic in m['subs']:
                st = fb // (2 if m['fmt'] == '0' else 4); subs.append(ib[st:st + ic])
            r.append(dict(nome=m['nome'], fileid=m['fileid'], pos=m['pos'], subs=subs, mats=[None] * len(subs), tf=None))
        return r
    if ext in ('glb', 'gltf'): return ler_gltf(caminho)
    return None   # fbx/prefab: sem leitor

def mundo(m):
    M = m.get('tf')
    if not M: return m['pos']
    return [(M[0][0] * x + M[0][1] * y + M[0][2] * z + M[0][3], M[1][0] * x + M[1][1] * y + M[1][2] * z + M[1][3], M[2][0] * x + M[2][1] * y + M[2][2] * z + M[2][3]) for x, y, z in m['pos']]

def integridade(m):
    """Triângulos degenerados, arestas abertas (borda de 1 face, soldando vértices na mesma posição a 0,1 mm), arestas com
    orientação incoerente (mesma aresta percorrida no mesmo sentido por 2 faces = face virada), submalhas vazias, NaN."""
    P = mundo(m); q = {}; key = []
    for p in P:
        k = (round(p[0] * 1e4), round(p[1] * 1e4), round(p[2] * 1e4)); key.append(q.setdefault(k, len(q)))
    deg = 0; tri = 0; arestas = collections.Counter(); dirig = collections.Counter(); vazias = 0; nan = any(math.isnan(c) for p in P for c in p)
    area_tot = 0.0
    for s in m['subs']:
        if len(s) < 3: vazias += 1; continue
        for i in range(0, len(s) - 2, 3):
            a, b, c = s[i], s[i + 1], s[i + 2]
            if max(a, b, c) >= len(P): deg += 1; continue
            tri += 1
            pa, pb, pc = P[a], P[b], P[c]
            u = [pb[j] - pa[j] for j in range(3)]; v = [pc[j] - pa[j] for j in range(3)]
            n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]); ar = 0.5 * math.sqrt(sum(x * x for x in n))
            area_tot += ar
            ka, kb, kc = key[a], key[b], key[c]
            if ar < 1e-8 or ka == kb or kb == kc or ka == kc: deg += 1; continue
            for x, y in ((ka, kb), (kb, kc), (kc, ka)):
                arestas[(min(x, y), max(x, y))] += 1; dirig[(x, y)] += 1
    abertas = sum(1 for e, n in arestas.items() if n == 1)
    viradas = sum(1 for e, n in dirig.items() if n > 1)
    xs = [p[0] for p in P] or [0]; ys = [p[1] for p in P] or [0]; zs = [p[2] for p in P] or [0]
    return dict(v=len(P), tri=tri, deg=deg, abertas=abertas, arestas=len(arestas), viradas=viradas, vazias=vazias, nan=nan,
                area=area_tot, caixa=(min(xs), min(ys), min(zs), max(xs), max(ys), max(zs)))
