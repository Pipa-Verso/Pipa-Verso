# linha tracejada na bochecha (costura da textura do Meshy): pixels escuros fora do padrão na pele da bochecha viram a pele em volta
import bpy, numpy as np
ob = bpy.data.objects['Digo_cabeca']; me = ob.data
img = bpy.data.images['digo_cabeca_cor']; W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
P = np.array([v.co[:] for v in me.vertices]); n = 0
for f in me.polygons:
    if f.material_index != 0: continue
    q = P[list(f.vertices)]; c = q.mean(0)
    if not (0.028 < abs(c[0]) < 0.095 and 1.262 < c[2] < 1.342 and c[1] < -0.05): continue   # bochechas (sem olho, nariz, boca)
    ce = np.array([0.0504 if c[0] > 0 else -0.0556, -0.133 + 0.0675, 1.360 - 0.012])
    if np.linalg.norm(c - ce) < 0.030: continue   # o olho (e a pálpebra) ficam de fora
    t = uv[list(f.loop_indices)] * [W, H]
    for k in range(1, len(t) - 1):
        A, B, C = t[0], t[k], t[k + 1]
        x0, y0 = np.floor(np.minimum(np.minimum(A, B), C)).astype(int) - 2; x1, y1 = np.ceil(np.maximum(np.maximum(A, B), C)).astype(int) + 2
        x0, y0 = max(0, x0), max(0, y0); x1, y1 = min(W - 1, x1), min(H - 1, y1)
        blk = px[y0:y1 + 1, x0:x1 + 1]; L = blk[..., :3].mean(2)
        med = np.median(L)
        ruim = L < med * 0.82
        if ruim.any() and (~ruim).sum() > 4:
            blk[ruim, :3] = np.median(blk[~ruim][:, :3], 0); n += int(ruim.sum()); px[y0:y1 + 1, x0:x1 + 1] = blk
img.pixels.foreach_set(px.ravel()); img.update(); img.save()
print('costura: pixels', n)
