# t05: lê .asset de Mesh do Unity (texto) -> vértices, normais, uv, triângulos (só canais float32 em stream 0)
import re, struct
def ler(caminho):
    s = open(caminho, encoding='utf-8').read()
    idx = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', s).group(1))
    fmt = int(re.search(r'm_IndexFormat: (\d)', s).group(1))
    tris = list(struct.unpack('<%d%s' % (len(idx) // (2 if fmt == 0 else 4), 'H' if fmt == 0 else 'I'), idx))
    vd = s[s.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    ch = re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    stride = len(data) // n
    def canal(i):
        st, off, f, d = map(int, ch[i])
        if d == 0: return None
        return [struct.unpack_from('<%df' % d, data, k * stride + off) for k in range(n)]
    subs = [(int(a), int(b)) for a, b in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)', s)]
    return dict(v=canal(0), n=canal(1), uv=canal(4), t=tris, subs=subs, stride=stride, texto=s)
