import bpy, numpy as np
ob = bpy.data.objects['Digo_cabeca']; me = ob.data
img = bpy.data.images['digo_cabeca_cor']; W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
vi = np.zeros(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
cor = np.zeros((len(me.vertices), 3)); cor[vi] = px[np.clip((uv[:, 1] * H).astype(int), 0, H - 1), np.clip((uv[:, 0] * W).astype(int), 0, W - 1), :3]
P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
lum = cor.mean(1); sat = cor.max(1) - cor.min(1)
zona = (np.abs(np.abs(P[:, 0]) - 0.052) < 0.035) & (np.abs(P[:, 2] - 1.348) < 0.035) & (P[:, 1] < -0.03)
branco = zona & (lum > 0.70) & (sat < 0.15)
for s in (1, -1):
    q = P[branco & (np.sign(P[:, 0]) == s)]
    print('lado', s, 'brancos', len(q), 'centro', q.mean(0).round(4), 'larg x', np.ptp(q[:, 0]).round(4), 'alt z', np.ptp(q[:, 2]).round(4), 'y', q[:, 1].min().round(4), q[:, 1].max().round(4))
    # ajusta esfera aos vértices brancos (mínimos quadrados)
    A = np.c_[2 * q, np.ones(len(q))]; bb = (q ** 2).sum(1); c, *_ = np.linalg.lstsq(A, bb, rcond=None)
    cen = c[:3]; r = np.sqrt(c[3] + (cen ** 2).sum()); print('   esfera centro', cen.round(4), 'raio', round(float(r), 4))
    # íris/pupila: escuros dentro da abertura (perto do centro dos brancos)
    esc = zona & (np.sign(P[:, 0]) == s) & (lum < 0.45) & (np.linalg.norm(P[:, [0, 2]] - q.mean(0)[[0, 2]], axis=1) < 0.012) & (P[:, 1] < q[:, 1].max())
    print('   escuros (íris) perto', int(esc.sum()))
