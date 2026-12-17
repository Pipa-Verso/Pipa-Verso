import bpy, bmesh, numpy as np, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import unir, importlib; importlib.reload(unir)
o = bpy.data.objects['Digo_genies_6_pele']
P = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
for v in bm.verts: v.co = P[v.index]
for l, f in unir.lacos(bm, lambda e: max(v.co.z for v in e.verts) > 1.05):
    q = np.array([v.co[:] for v in l])
    print('laço', len(l), 'fechado' if f else 'aberto', 'z', q[:,2].min().round(3), q[:,2].max().round(3), 'x', q[:,0].min().round(3), q[:,0].max().round(3), 'y', q[:,1].min().round(3), q[:,1].max().round(3))
