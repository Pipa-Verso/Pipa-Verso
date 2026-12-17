import bpy
from mathutils import Vector
sc = bpy.context.scene; arm0 = bpy.data.objects["GLTF_created_0"]; g0 = bpy.data.objects["mesh_0"]; o43 = bpy.data.objects["Object_43"]
cols = [c for c in bpy.data.collections]; vis = {c.name: c.hide_viewport for c in cols}
for c in cols: c.hide_viewport = (c.name not in ("Onca",))
sc.frame_set(0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
ws = []
for src in (g0, o43):
    me = src.evaluated_get(dg).to_mesh(); ws += [src.matrix_world @ v.co for v in me.vertices]; src.evaluated_get(dg).to_mesh_clear()
zmin = min(w.z for w in ws); pe = [w for w in ws if w.z < zmin + 0.008]; yc = (min(w.y for w in pe) + max(w.y for w in pe)) / 2; xc = (min(w.x for w in ws) + max(w.x for w in ws)) / 2
T = lambda p: (p - Vector((xc, yc, zmin))) * 3.2
for pb in arm0.pose.bones:
    h = T(arm0.matrix_world @ pb.head); t = T(arm0.matrix_world @ pb.tail)
    print(f"{pb.name:45s} {tuple(round(x,3) for x in h)} -> {tuple(round(x,3) for x in t)}")
for c in cols: c.hide_viewport = vis[c.name]
