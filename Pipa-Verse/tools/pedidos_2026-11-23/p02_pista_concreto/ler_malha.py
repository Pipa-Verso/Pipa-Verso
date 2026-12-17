# P02 (23/11): lê uma malha .asset do Unity (texto) do disco e devolve vértices/triângulos/UV (sem abrir o Unity).
import re, struct, sys
def ler(path, idx=0):
    t = open(path, encoding='utf-8', errors='replace').read()
    docs = [d for d in re.split(r'\n--- ', t) if '\nMesh:' in d or d.startswith('!u!43')]
    d = docs[idx]
    nome = re.search(r'm_Name: (.*)', d).group(1)
    ib = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', d).group(1))
    fmt32 = re.search(r'm_IndexFormat: (\d)', d).group(1) == '1'
    idxs = struct.unpack('<%d%s' % (len(ib) // (4 if fmt32 else 2), 'I' if fmt32 else 'H'), ib)
    vd = d[d.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    chans = re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    size = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 10: 4, 11: 4}
    # stream 0 stride
    s0 = [(int(o), int(f), int(dm)) for st, o, f, dm in chans if st == '0' and int(dm) > 0]
    stride = max(o + size[f] * (dm & 15) for o, f, dm in s0)
    # se houver stream 1, o stream 0 vem primeiro e ocupa n*stride (alinhado a 16)
    pos = []; uv = []
    ch = [(i, int(st), int(o), int(f), int(dm) & 15) for i, (st, o, f, dm) in enumerate(chans)]
    for k in range(n):
        b = k * stride
        pos.append(struct.unpack_from('<3f', data, b))
    uvc = [c for c in ch if c[0] == 4 and c[4] == 2]
    if uvc and uvc[0][1] == 0 and uvc[0][3] == 0:
        o = uvc[0][2]
        uv = [struct.unpack_from('<2f', data, k * stride + o) for k in range(n)]
    tris = [idxs[i:i + 3] for i in range(0, len(idxs) - 2, 3)]
    return nome, pos, tris, uv, stride
if __name__ == '__main__':
    nome, pos, tris, uv, st = ler(sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 0)
    print(nome, len(pos), 'vert', len(tris), 'tri', 'stride', st, 'uv', len(uv))
    xs = [p[0] for p in pos]; ys = [p[1] for p in pos]; zs = [p[2] for p in pos]
    print('x', min(xs), max(xs), 'y', min(ys), max(ys), 'z', min(zs), max(zs))
    if uv: print('uv u', min(u[0] for u in uv), max(u[0] for u in uv), 'v', min(u[1] for u in uv), max(u[1] for u in uv))
