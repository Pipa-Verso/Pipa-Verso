"""Lê malhas Unity em YAML (.asset) e devolve vértices/triângulos. Uso como módulo: ler(arquivo, fileID|None)."""
import re, struct, sys
import numpy as np
FMT = {0: ('f', 4), 1: ('e', 2), 2: ('B', 1), 3: ('b', 1), 4: ('H', 2), 5: ('h', 2), 10: ('I', 4), 11: ('i', 4)}
def blocos(arq):
    txt = open(arq, encoding='utf-8', errors='replace').read()
    partes = re.split(r'^--- !u!43 &(-?\d+)\s*$', txt, flags=re.M)
    for i in range(1, len(partes), 2): yield partes[i], partes[i + 1]
def decod(fid, s):
    nome = re.search(r'm_Name: (.*)', s).group(1).strip()
    ifmt = int(re.search(r'm_IndexFormat: (\d)', s).group(1))
    ib = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', s).group(1))
    idx = np.frombuffer(ib, dtype=np.uint16 if ifmt == 0 else np.uint32).astype(np.int64)
    nv = int(re.search(r'm_VertexCount: (\d+)', s).group(1))
    ch = re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', s)
    vd = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', s).group(1))
    # tamanho do vértice por stream
    tam = {}
    for st, off, fm, dim in ch:
        st, off, fm, dim = int(st), int(off), int(fm), int(dim) & 0xF
        if dim == 0: continue
        tam[st] = max(tam.get(st, 0), off + FMT[fm][1] * dim)
    base = {}; acc = 0
    for st in sorted(tam):
        base[st] = acc; acc += tam[st] * nv
        acc = (acc + 15) // 16 * 16
    st, off, fm, dim = [int(x) for x in ch[0]]
    assert fm == 0
    stride = tam[st]
    raw = np.frombuffer(vd, dtype=np.uint8)
    V = np.zeros((nv, 3))
    for k in range(3):
        cols = np.array([base[st] + i * stride + off + 4 * k for i in range(nv)])
        V[:, k] = np.frombuffer(b''.join(raw[c:c + 4].tobytes() for c in cols), dtype=np.float32)
    # submeshes
    subs = re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: (\d+)\s+baseVertex: (\d+)', s)
    tris = []
    esz = 2 if ifmt == 0 else 4
    for fb, ic, top, bv in subs:
        a = int(fb) // esz; n = int(ic)
        tris.append(idx[a:a + n].reshape(-1, 3) + int(bv))
    return nome, V, tris
def ler(arq, fid=None, nome=None):
    for f, s in blocos(arq):
        if fid is not None and f != str(fid): continue
        if nome is not None and f'm_Name: {nome}\n' not in s: continue
        return decod(f, s)
if __name__ == '__main__':
    n, V, T = ler(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] != '-' else None, sys.argv[3] if len(sys.argv) > 3 else None)
    print(n, V.shape, [t.shape for t in T], V.min(0), V.max(0))
