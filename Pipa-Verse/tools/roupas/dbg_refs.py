import bpy, numpy as np
for n in ('Ref_hoodie_F_0_roupa', 'Ref_sweater_F_0_roupa', 'Ref_track_F_0_roupa'):
    o = bpy.data.objects[n]; v = np.array([o.matrix_world @ x.co for x in o.data.vertices])
    tronco = v[np.abs(v[:, 0]) < 0.10]
    print('R', n, 'z', v[:, 2].min().round(3), v[:, 2].max().round(3), 'x', v[:, 0].max().round(3), 'tronco zmin', tronco[:, 2].min().round(3))
