"""Item 04: diagnóstico — por triângulo da submalha 0, normal guardada nos vértices x normal geométrica."""
import re, sys, numpy as np
for path in sys.argv[1:]:
    d = open(path, encoding='utf-8').read(); vd = d[d.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    arr = np.frombuffer(data[:n * 48], np.uint8).reshape(n, 48)
    pos = arr[:, 0:12].copy().view('<f4').reshape(n, 3); nr = arr[:, 12:24].copy().view('<f4').reshape(n, 3)
    uv = arr[:, 40:48].copy().view('<f4').reshape(n, 2)
    subs = [(int(a), int(b), int(c)) for a, b, c in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: \d+\s+baseVertex: (\d+)', d)]
    fmt32 = re.search(r'm_IndexFormat: (\d)', d).group(1) == '1'
    idx = np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', d).group(1)), '<u4' if fmt32 else '<u2').astype(int)
    bpi = 4 if fmt32 else 2
    for si, (fb, ic, bv) in enumerate(subs):
        t = (idx[fb // bpi: fb // bpi + ic] + bv).reshape(-1, 3)
        a, b, c = pos[t[:, 0]], pos[t[:, 1]], pos[t[:, 2]]
        g = np.cross(b - a, c - a); ar = np.linalg.norm(g, axis=1) / 2; g = g / np.maximum(1e-9, 2 * ar[:, None])
        up = np.abs(g[:, 1]) > 0.9
        ny = nr[t].mean(1)[:, 1]
        # densidade de UV: u por metro
        du = np.linalg.norm(uv[t[:, 1]] - uv[t[:, 0]], axis=1) / np.maximum(1e-6, np.linalg.norm(b - a, axis=1))
        print('%s sub%d: %d tri, %.0f m2 para cima | geom y<0 (virado p/ baixo): %.0f m2 | normal guardada y<0.9 nos de cima: %.0f m2 | uv/m mediana %.2f, >3: %.0f m2, <0.1: %.0f m2' % (
            path.split('/')[-1], si, len(t), ar[up].sum(), ar[up & (g[:, 1] < 0)].sum(), ar[up & (ny < 0.9)].sum(), np.median(du[up]), ar[up & (du > 3)].sum(), ar[up & (du < 0.1)].sum()))
