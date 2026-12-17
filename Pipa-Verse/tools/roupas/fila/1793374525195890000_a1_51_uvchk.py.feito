NOMES = ['A1_Jaqueta_Azul', 'A1_Jaqueta', 'A1_Calca']
import bpy, numpy as np
def sobreposicao(o, N=512):
    me = o.data; uv = me.uv_layers['map1'].data
    cnt = np.zeros((N, N), np.int32)
    for p in me.polygons:
        pts = np.array([uv[li].uv[:] for li in p.loop_indices]) * N
        for k in range(1, len(pts) - 1):
            a, b, c = pts[0], pts[k], pts[k + 1]
            x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int)
            x0 = max(x0, 0); y0 = max(y0, 0); x1 = min(x1, N - 1); y1 = min(y1, N - 1)
            if x1 < x0 or y1 < y0: continue
            X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-12: continue
            l1 = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d
            l2 = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d
            m = (l1 > 0) & (l2 > 0) & (1 - l1 - l2 > 0)
            cnt[y0:y1 + 1, x0:x1 + 1] += m
    return int((cnt > 1).sum()), int((cnt > 0).sum())
for n in NOMES:
    print(n, sobreposicao(bpy.data.objects[n]))
