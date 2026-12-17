# 11/11/2026 (agente 1E): lê uma malha Unity em YAML (.asset de texto): vértices (posição) e triângulos por submesh.
import re, struct, sys, numpy as np
def ler(p):
    t = open(p, encoding='utf-8').read()
    subs = []
    for m in re.finditer(r'firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: \d+\n\s+baseVertex: (\d+)\n\s+firstVertex: (\d+)\n\s+vertexCount: (\d+)', t):
        subs.append(tuple(int(x) for x in m.groups()))
    fmt = int(re.search(r'm_IndexFormat: (\d+)', t).group(1))
    ib = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', t).group(1))
    idx = np.frombuffer(ib, dtype=np.uint16 if fmt == 0 else np.uint32)
    vc = int(re.search(r'm_VertexCount: (\d+)', t).group(1))
    vd = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', t).group(1))
    stride = len(vd) // vc
    pos = np.array([struct.unpack_from('<3f', vd, i * stride) for i in range(vc)])
    tris = []
    for fb, ic, bv, fv, vcn in subs:
        s = fb // (2 if fmt == 0 else 4)
        tris.append(idx[s:s + ic].astype(int).reshape(-1, 3) + bv)
    return pos, tris, stride
if __name__ == '__main__':
    pos, tris, st = ler(sys.argv[1]); k = int(sys.argv[2])
    v = pos[np.unique(tris[k])]
    print('stride', st, 'submeshes', len(tris), 'sub', k, 'tris', len(tris[k]), 'verts', len(v))
    print('min', v.min(0), 'max', v.max(0))
    for x in sorted(set(map(tuple, np.round(v, 4)))): print(x)
