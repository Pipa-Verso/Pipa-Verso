# t25 (12/11): por .glb, fração de triângulos com enrolamento contrário à normal do vértice (face invertida = some de frente,
# deixa ver por dentro) e materiais doubleSided. Só leitura.
import json, struct, sys, os, numpy as np
CT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NC = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
def ler(p):
    d = open(p, 'rb').read(); l = struct.unpack('<I', d[12:16])[0]; g = json.loads(d[20:20+l])
    o = 20 + l; bl = struct.unpack('<I', d[o:o+4])[0]; return g, d[o+8:o+8+bl]
def acc(g, b, i):
    a = g['accessors'][i]; bv = g['bufferViews'][a['bufferView']]; t = CT[a['componentType']]; n = NC[a['type']]
    off = bv.get('byteOffset', 0) + a.get('byteOffset', 0); st = bv.get('byteStride', 0); cnt = a['count']; isz = np.dtype(t).itemsize * n
    if st and st != isz:
        raw = np.frombuffer(b, np.uint8, cnt * st, off).reshape(cnt, st)[:, :isz].copy(); return raw.view(t).reshape(cnt, n)
    return np.frombuffer(b, t, cnt * n, off).reshape(cnt, n) if n > 1 else np.frombuffer(b, t, cnt, off)
def analisa(p):
    g, b = ler(p); mats = g.get('materials', []); res = []; tot = inv = 0
    for mi, m in enumerate(g.get('meshes', [])):
        for pr in m['primitives']:
            at = pr['attributes']
            if 'NORMAL' not in at or 'indices' not in pr: continue
            P = acc(g, b, at['POSITION']).astype(np.float64); N = acc(g, b, at['NORMAL']).astype(np.float64)
            I = acc(g, b, pr['indices']).astype(np.int64).reshape(-1, 3)
            fn = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]); area = np.linalg.norm(fn, axis=1)
            vn = N[I[:, 0]] + N[I[:, 1]] + N[I[:, 2]]; ok = area > 1e-10
            d = np.einsum('ij,ij->i', fn[ok], vn[ok]); a = area[ok]
            ainv = a[d < 0].sum(); at_ = a.sum(); tot += at_; inv += ainv
            mt = pr.get('material'); ds = mats[mt].get('doubleSided', False) if mt is not None else False
            nm = mats[mt].get('name', '?') if mt is not None else '-'
            if at_ > 0 and ainv / at_ > 0.05: res.append((m.get('name', '?'), nm, round(ainv / at_, 2), round(at_, 1), ds))
    return tot, inv, res
if __name__ == '__main__':
    for p in sys.argv[1:]:
        tot, inv, res = analisa(p)
        print(f"{os.path.basename(p)}: invertido {inv / max(tot, 1e-9):.1%} da área; peças>5%: {len(res)}")
        for r in sorted(res, key=lambda r: -r[2] * r[3])[:8]: print("   ", r)
