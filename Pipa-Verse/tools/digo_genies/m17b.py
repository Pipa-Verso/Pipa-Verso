import bpy, bmesh, numpy as np, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import unir, pescoco as PC, importlib; importlib.reload(unir)
from mathutils import Vector
o = bpy.data.objects['Digo_genies_3_pele']
P = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
for v in bm.verts: v.co = Vector(P[v.index])
for lay in list(bm.verts.layers.shape): bm.verts.layers.shape.remove(lay)
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 1.205), plane_no=(0, 0, 1), clear_outer=True)
for l, f in unir.lacos(bm, lambda e: True):
    q = np.array([v.co[:] for v in l]); print(len(l), f, 'z', q[:,2].min().round(3), q[:,2].max().round(3), 'x', q[:,0].min().round(3), q[:,0].max().round(3))
print('z do pele3 min', P[:,2].min())
