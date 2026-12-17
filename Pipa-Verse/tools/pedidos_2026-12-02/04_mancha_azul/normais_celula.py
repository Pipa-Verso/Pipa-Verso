"""Item 04 (02/12): SÓ LEITURA. Para cada malha .asset (formato de vértice lido do próprio arquivo), nas faces de cima
(|normal geométrica y| > 0,9): área total, área virada para baixo (geometria), área com normal GUARDADA y < 0,9, e a cor de
vértice média se houver canal de cor. Uso: python normais_celula.py <saida.tsv> <arquivos ou pastas...>"""
import re, sys, os, glob, numpy as np
FMT = {0: ('<f4', 4), 1: ('<f2', 2), 2: ('u1', 1), 3: ('i1', 1), 4: ('<u2', 2), 5: ('<i2', 2)}
def ler(path):
    d = open(path, encoding='utf-8', errors='replace').read()
    vd = d[d.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    ch = [(int(a), int(b), int(c), int(e)) for a, b, c, e in re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)]
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    use = [(i, c) for i, c in enumerate(ch) if (c[3] & 15) > 0 and c[0] == 0]
    stride = max(c[1] + FMT[c[2]][1] * (c[3] & 15) for i, c in use)
    arr = np.frombuffer(data[:n * stride], np.uint8).reshape(n, stride)
    def canal(i):
        c = ch[i]
        if c[0] != 0 or (c[3] & 15) == 0: return None
        dt, sz = FMT[c[2]]; k = c[3] & 15
        v = arr[:, c[1]:c[1] + sz * k].copy().view(dt).reshape(n, k).astype(float)
        if c[2] == 2: v /= 255.0
        return v
    subs = [(int(a), int(b), int(c)) for a, b, c in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: \d+\s+baseVertex: (\d+)', d)]
    fmt32 = re.search(r'm_IndexFormat: (\d)', d).group(1) == '1'
    idx = np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', d).group(1)), '<u4' if fmt32 else '<u2').astype(int)
    bpi = 4 if fmt32 else 2
    tris = [(idx[fb // bpi: fb // bpi + ic] + bv).reshape(-1, 3) for fb, ic, bv in subs]
    return canal(0), canal(1), canal(3) if len(ch) > 3 else None, tris
out = open(sys.argv[1], 'w', encoding='utf-8')
out.write('arquivo\tsub\tarea_cima\tarea_virada_baixo\tarea_normal_ruim\tcor_media\n')
arqs = []
for a in sys.argv[2:]:
    arqs += sorted(glob.glob(os.path.join(a, '*.asset'))) if os.path.isdir(a) else [a]
for p in arqs:
    try: P, N, C, T = ler(p)
    except Exception as e: out.write('%s\t-\tERRO %s\n' % (os.path.basename(p), e)); continue
    for si, t in enumerate(T):
        if len(t) == 0: continue
        a, b, c = P[t[:, 0]], P[t[:, 1]], P[t[:, 2]]
        g = np.cross(b - a, c - a); L = np.linalg.norm(g, axis=1); ar = L / 2; g = g / np.maximum(L[:, None], 1e-12)
        cima = np.abs(g[:, 1]) > 0.9
        if not cima.any(): continue
        ruim = cima & (N[t].mean(1)[:, 1] < 0.9) if N is not None else cima
        cor = '-' if C is None else ','.join('%.2f' % v for v in C[t[cima]].reshape(-1, C.shape[1]).mean(0))
        out.write('%s\t%d\t%.1f\t%.1f\t%.1f\t%s\n' % (os.path.basename(p), si, ar[cima].sum(), ar[cima & (g[:, 1] < 0)].sum(), ar[ruim].sum(), cor))
out.close()
