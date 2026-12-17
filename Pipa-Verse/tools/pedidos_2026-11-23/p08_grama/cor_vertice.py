"""Lê cor de vértice (canal 3) de um .asset de Mesh em texto e dá a média/distribuição de R,G,B (mistura do TerrenoMistura:
R=terra, G=areia, B=cascalho, grama = 1-R-G-B).  Uso: python cor_vertice.py <malha.asset> [...]"""
import re, sys, struct
FMT = {0: ('f', 4), 1: ('e', 2), 2: ('B', 1)}
def ler(p):
    t = open(p, encoding='utf-8', errors='ignore').read()
    vd = t[t.index('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    ch = re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)
    ch = [tuple(map(int, c)) for c in ch]
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)', vd).group(1))
    # stride do stream 0
    stride = 0
    for s, o, f, d in ch:
        if s == 0 and d: stride = max(stride, o + FMT[f][1] * (d & 0xF))
    s, o, f, d = ch[3]
    if not d: return n, None
    c, sz = FMT[f]
    cores = []
    for i in range(n):
        b = i * stride + o
        v = struct.unpack('<' + c * d, data[b:b + sz * d])
        if f == 2: v = [x / 255 for x in v]
        cores.append(v)
    return n, cores
for p in sys.argv[1:]:
    n, cores = ler(p)
    if cores is None: print(p, n, 'SEM COR'); continue
    m = [sum(c[k] for c in cores) / n for k in range(3)]
    grama = sum(1 for c in cores if c[0] + c[1] + c[2] < 0.5) / n
    print(p.split('/')[-1], 'verts', n, 'media RGB %.3f %.3f %.3f' % tuple(m), 'frac_grama %.2f' % grama)
