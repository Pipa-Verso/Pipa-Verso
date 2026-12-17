import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
z = np.load(D+"ajuste_fino.npz"); X = z['X']
me = bpy.data.objects['D_rosto'].data; kb = me.shape_keys.key_blocks
B = np.array([v.co for v in kb[0].data]); F = np.array([v.co for v in kb['EYES_CLOSED_L'].data])
mv = np.linalg.norm(F-B, axis=1); top = np.argsort(-mv)[:25]
anel = np.vstack([X[z['aneisE']], X[z['aneisD']]])
d = np.sqrt(((B[top][:,None]-anel[None])**2).sum(-1)).min(1)
im = bpy.data.images['pele_rosto_cor']; res = im.size[0]; a = np.empty(res*res*4, np.float32); im.pixels.foreach_get(a); a = a.reshape(res,res,4)
uvd = {}
for l in me.loops: uvd.setdefault(l.vertex_index, me.uv_layers[0].data[l.index].uv.copy())
for i, v in enumerate(top):
    u = uvd[v]; px = a[int(u[1]*res)%res, int(u[0]*res)%res, :3]
    print(v, 'move mm', round(mv[v]*1000,1), 'dist anel mm', round(d[i]*1000,1), 'uv', tuple(round(x,3) for x in u), 'cor', px.round(2))
