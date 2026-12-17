import bpy, bmesh, numpy as np
ob = bpy.data.objects['Digo_cabeca']; bm = bmesh.new(); bm.from_mesh(ob.data)
zc = 1.202
b = [e for e in bm.edges if e.is_boundary]
print('bordas abertas', len(b))
for e in b[:0]: pass
q = np.array([[(v.co.x, v.co.y, v.co.z) for v in e.verts][0] for e in b])
if len(q):
    for z0 in np.arange(1.19, 1.30, 0.01):
        m = (q[:, 2] >= z0) & (q[:, 2] < z0 + 0.01); print(f'z {z0:.2f}: {m.sum()} bordas', q[m][:, :2].round(3)[:3].tolist() if m.any() else '')
# faces da cabeça (material 0) logo acima do corte: normal para baixo?
fs = [f for f in bm.faces if f.material_index == 0 and f.calc_center_median().z < zc + 0.025]
nz = np.array([f.normal.z for f in fs]); print('faces perto do corte', len(fs), 'normal z média', nz.mean().round(2), 'viradas p/ baixo', int((nz < -0.5).sum()))
