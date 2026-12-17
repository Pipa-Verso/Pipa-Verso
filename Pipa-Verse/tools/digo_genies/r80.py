import bpy, numpy as np
o = bpy.data.objects['Bone_N3_Digo_M']; me = o.data; me.calc_loop_triangles()
vals = np.array([x.value for x in me.attributes['peca'].data])
for ti in (813, 675, 30):
    t = me.loop_triangles[ti]; p = me.polygons[t.polygon_index]
    print(ti, 'poligono', p.index, 'peça', vals[p.index], 'normal', np.round(p.normal[:], 2), 'verts', list(t.vertices))
print('peças do boné:', {int(k): int((vals == k).sum()) for k in np.unique(vals)})
