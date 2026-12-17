"""Item 04: diagnóstico — normal guardada (canal 1) e UV0 da submalha 0 das malhas do parque."""
import re, sys, numpy as np
for path in sys.argv[1:]:
    d = open(path, encoding='utf-8').read()
    vd = d[d.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    ch = [(int(a), int(b), int(c), int(e)) for a, b, c, e in re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)]
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    size = {0: 4, 1: 2}
    s0 = [(o, f, dm & 15) for st, o, f, dm in ch if st == 0 and (dm & 15) > 0]
    stride = max(o + size.get(f, 4) * dm for o, f, dm in s0)
    arr = np.frombuffer(data[:n * stride], np.uint8).reshape(n, stride)
    pos = arr[:, 0:12].copy().view('<f4').reshape(n, 3)
    nrm = arr[:, ch[1][1]:ch[1][1] + 12].copy().view('<f4').reshape(n, 3)
    uv = [c for c in ch if c[0] == 0][4] if len(ch) > 4 else None
    top = pos[:, 1] > 0.1
    print(path.split('/')[-1], 'n', n, 'canais', ch[:6])
    print('  topo: normal y média %.3f  min %.3f' % (nrm[top, 1].mean(), nrm[top, 1].min()))
    if uv and uv[3] & 15:
        u = arr[:, uv[1]:uv[1] + 8].copy().view('<f4').reshape(n, 2) if uv[2] == 0 else None
        if u is not None: print('  uv topo: u %.2f..%.2f v %.2f..%.2f | pos x %.1f..%.1f' % (u[top,0].min(), u[top,0].max(), u[top,1].min(), u[top,1].max(), pos[top,0].min(), pos[top,0].max()))
