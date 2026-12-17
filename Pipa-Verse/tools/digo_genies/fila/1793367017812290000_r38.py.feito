import bpy, numpy as np
b = bpy.data.objects['Bermuda_Digo_M']; B = np.array([v.co[:] for v in b.data.shape_keys.key_blocks['Digo'].data])
vals = np.array([x.value for x in b.data.attributes['peca'].data])
for k in (7, 8):
    vs = sorted({i for p in b.data.polygons if vals[p.index] == k for i in p.vertices}); Q = B[vs]
    print('peça', k, len(vs), 'z', Q[:, 2].min().round(3), Q[:, 2].max().round(3), 'y', Q[:, 1].min().round(3), Q[:, 1].max().round(3), 'x', Q[:, 0].min().round(3), Q[:, 0].max().round(3))
c = bpy.data.objects['Camiseta_Digo_M']; C = np.array([v.co[:] for v in c.data.shape_keys.key_blocks['Digo'].data])
f = C[(np.abs(C[:, 0]) < 0.03) & (C[:, 1] < 0)]; print('camiseta frente meio z min', f[:, 2].min().round(3), 'y na barra', f[f[:, 2] < f[:, 2].min() + 0.01, 1].mean().round(3))
