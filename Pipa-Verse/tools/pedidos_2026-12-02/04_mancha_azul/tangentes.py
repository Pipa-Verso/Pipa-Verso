"""Item 04: diagnóstico — tangentes (canal 2) dos vértices do topo."""
import re, sys, numpy as np
for path in sys.argv[1:]:
    d = open(path, encoding='utf-8').read(); vd = d[d.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    arr = np.frombuffer(data[:n * 48], np.uint8).reshape(n, 48)
    pos = arr[:, 0:12].copy().view('<f4').reshape(n, 3); t = arr[:, 24:40].copy().view('<f4').reshape(n, 4)
    top = pos[:, 1] > 0.1
    T = t[top]
    print(path.split('/')[-1], 'tangente topo: |xyz| média %.3f, y média %.3f, w valores %s, %% tangente quase vertical %.1f' % (
        np.linalg.norm(T[:, :3], axis=1).mean(), np.abs(T[:, 1]).mean(), np.unique(np.round(T[:, 3], 2))[:5], 100 * (np.abs(T[:, 1]) > 0.5).mean()))
