"""Lê canais de um Mesh .asset em texto (Unity) e resume: canais presentes, normais (média de y, fração apontando p/ cima),
cor de vértice. Uso: python malha_info.py <malha.asset> [...]"""
import re, sys, struct
FMT = {0: ('f', 4), 1: ('e', 2), 2: ('B', 1), 3: ('b', 1)}
NOMES = ['pos', 'nrm', 'tan', 'cor', 'uv0', 'uv1', 'uv2', 'uv3', 'uv4', 'uv5', 'uv6', 'uv7', 'peso', 'ossos']
def info(p):
    t = open(p, encoding='utf-8', errors='ignore').read()
    vd = t[t.index('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    ch = [tuple(map(int, c)) for c in re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)]
    hx = re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1)
    data = bytes.fromhex(hx)
    stride = max(o + FMT.get(f, ('f', 4))[1] * (d & 0xF) for s, o, f, d in ch if s == 0 and d)
    pres = [NOMES[i] for i, c in enumerate(ch) if c[3]]
    def canal(i):
        s, o, f, d = ch[i]; c, sz = FMT[f]; d &= 0xF
        for v in range(n):
            b = v * stride + o
            yield struct.unpack('<' + c * d, data[b:b + sz * d])
    ns = list(canal(1)) if ch[1][3] else []
    cima = sum(1 for x in ns if x[1] > 0.5) / max(1, len(ns))
    baixo = sum(1 for x in ns if x[1] < -0.5) / max(1, len(ns))
    zero = sum(1 for x in ns if abs(x[0]) + abs(x[1]) + abs(x[2]) < 0.1) / max(1, len(ns))
    print(__import__('os').path.basename(p)[:70], 'v', n, 'canais', pres, 'normal cima %.2f baixo %.2f zero %.2f' % (cima, baixo, zero))
for p in sys.argv[1:]:
    try: info(p)
    except Exception as e: print(p, 'ERRO', e)
