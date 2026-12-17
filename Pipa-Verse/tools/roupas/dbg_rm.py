import bpy, bmesh, numpy as np, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import tenis_ref as R; importlib.reload(R)
bm = R._bm_de('Ref_tenis_F_0_roupa')
ped = R._pedacos(bm)
sola = [c for c in ped if max(v.co.z for v in c) < 0.02]
print('RM pedacos sola', [len(c) for c in sola][:10])
sv = set(v for c in sola for v in c)
tmp = bmesh.new(); mp = {}
for f in bm.faces:
    if all(v in sv for v in f.verts):
        tmp.faces.new([mp.setdefault(v, tmp.verts.new(v.co)) for v in f.verts])
print('RM tmp abertas', sum(1 for e in tmp.edges if e.is_boundary), 'faces', len(tmp.faces))
me = bpy.data.meshes.new('t'); tmp.to_mesh(me); ob = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(ob)
for vs, dec in ((0.0014, None), (0.0014, 0.15)):
    ob.modifiers.clear(); m = ob.modifiers.new('rm', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = vs
    if dec: d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = dec
    dg = bpy.context.evaluated_depsgraph_get(); me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
    b2 = bmesh.new(); b2.from_mesh(me2); z = [v.co.z for v in b2.verts]
    print('RM', vs, dec, 'vert', len(b2.verts), 'abertas', sum(1 for e in b2.edges if e.is_boundary), 'z', round(min(z), 3), round(max(z), 3)); b2.free()
bpy.data.objects.remove(ob)
