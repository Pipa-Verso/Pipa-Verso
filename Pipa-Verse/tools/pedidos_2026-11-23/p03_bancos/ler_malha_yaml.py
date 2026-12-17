"""Lê uma Mesh (!u!43) de um .asset YAML do Unity e devolve vértices/índices (para comparar malha antes x depois)."""
import re, struct, sys
def ler(caminho, fileid=None, nome=None):
    t = open(caminho, encoding='utf-8', errors='replace').read()
    docs = re.split(r'\n--- ', t)
    out = []
    for d in docs:
        m = re.match(r'(?:--- )?!u!43 &(-?\d+)', d)
        if not m: continue
        fid = m.group(1); nm = re.search(r'm_Name: (.*)', d).group(1).strip()
        if fileid and fid != str(fileid): continue
        if nome and nm != nome: continue
        vc = int(re.search(r'm_VertexCount: (\d+)', d).group(1))
        chans = re.findall(r'- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)', d)
        stride = 0
        for s, o, f, dim in chans:
            dim = int(dim)
            if dim: stride = max(stride, int(o) + 4 * dim if f == '0' else int(o) + 2 * dim)
        hexd = re.search(r'_typelessdata: ([0-9a-f]*)', d).group(1)
        data = bytes.fromhex(hexd)
        stride = len(data) // vc if vc else stride
        pos = [struct.unpack_from('<3f', data, i * stride) for i in range(vc)]
        ib = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', d).group(1))
        fmt = re.search(r'm_IndexFormat: (\d)', d).group(1)
        idx = list(struct.unpack('<%d%s' % (len(ib) // (2 if fmt == '0' else 4), 'H' if fmt == '0' else 'I'), ib))
        subs = [(int(a), int(b)) for a, b in re.findall(r'firstByte: (\d+)\n\s+indexCount: (\d+)', d)]
        out.append(dict(fileid=fid, nome=nm, pos=pos, idx=idx, subs=subs, fmt=fmt, stride=stride))
    return out
if __name__ == '__main__':
    for m in ler(sys.argv[1]):
        xs = [p[0] for p in m['pos']]; ys = [p[1] for p in m['pos']]; zs = [p[2] for p in m['pos']]
        print(m['fileid'], m['nome'], len(m['pos']), 'vert', len(m['idx']) // 3, 'tri', 'stride', m['stride'],
              'bounds', (round(min(xs),3), round(max(xs),3)), (round(min(ys),3), round(max(ys),3)), (round(min(zs),3), round(max(zs),3)))
