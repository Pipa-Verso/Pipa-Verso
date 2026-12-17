# o12c (13/11/2026): lê um .glb (só leitura) e lista, por material, as peças conexas (caixas) — para achar portões/portas de garagem
import json, struct, sys, numpy as np
from collections import defaultdict
def ler(f):
    b = open(f, 'rb').read(); l = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + l])
    o = 20 + l; l2 = struct.unpack('<I', b[o:o + 4])[0]; bin_ = b[o + 8:o + 8 + l2]
    def acc(i):
        a = j['accessors'][i]; bv = j['bufferViews'][a['bufferView']]
        n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a['componentType']]
        st = bv.get('byteStride', 0); off = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
        if st and st != n * np.dtype(dt).itemsize:
            raw = np.frombuffer(bin_, dtype=np.uint8, count=st * a['count'], offset=off).reshape(a['count'], st)
            return raw[:, :n * np.dtype(dt).itemsize].copy().view(dt).reshape(a['count'], n)
        return np.frombuffer(bin_, dtype=dt, count=a['count'] * n, offset=off).reshape(a['count'], n) if n > 1 else np.frombuffer(bin_, dtype=dt, count=a['count'], offset=off)
    return j, acc
def comps(pos, idx):
    pai = list(range(len(pos)))
    def f(x):
        while pai[x] != x: pai[x] = pai[pai[x]]; x = pai[x]
        return x
    # vértices na mesma posição contam como o mesmo
    chave = {}
    for i, p in enumerate(np.round(pos, 4)):
        k = tuple(p); 
        if k in chave: pai[f(i)] = f(chave[k])
        else: chave[k] = i
    t = idx.reshape(-1, 3)
    for a, b, c in t: pai[f(a)] = f(b); pai[f(b)] = f(c)
    g = defaultdict(list)
    for i in range(len(pos)): g[f(i)].append(i)
    return list(g.values())
if __name__ == '__main__':
    j, acc = ler(sys.argv[1])
    for m in j['meshes']:
        for pr in m['primitives']:
            pos = acc(pr['attributes']['POSITION']); idx = acc(pr['indices']).astype(np.int64)
            mat = j['materials'][pr['material']]['name'] if 'material' in pr else '-'
            cs = comps(pos, idx)
            print(f"== {m['name']} mat={mat} v={len(pos)} pecas={len(cs)}")
            for c in sorted(cs, key=lambda c: -len(c))[:12]:
                p = pos[c]; mn = p.min(0); mx = p.max(0); s = mx - mn
                print(f"   n={len(c):5d} min={np.round(mn,2)} max={np.round(mx,2)} tam={np.round(s,2)}")
