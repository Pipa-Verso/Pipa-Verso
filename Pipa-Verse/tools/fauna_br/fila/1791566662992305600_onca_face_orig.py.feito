import bpy
from mathutils import Vector
sc = bpy.context.scene; g0 = bpy.data.objects["mesh_0"]; o43 = bpy.data.objects["Object_43"]
cols = list(bpy.data.collections); vis = {c.name: c.hide_viewport for c in cols}
for c in cols: c.hide_viewport = (c.name != "Onca")
sc.frame_set(0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
ws = []
for src in (g0, o43):
    me = src.evaluated_get(dg).to_mesh(); ws += [src.matrix_world @ v.co for v in me.vertices]; src.evaluated_get(dg).to_mesh_clear()
zmin = min(w.z for w in ws); pe = [w for w in ws if w.z < zmin + 0.008]; yc = (min(w.y for w in pe) + max(w.y for w in pe)) / 2; xc = (min(w.x for w in ws) + max(w.x for w in ws)) / 2
T = lambda p: (p - Vector((xc, yc, zmin))) * 3.2
me = g0.evaluated_get(dg).to_mesh(); P = [T(g0.matrix_world @ v.co) for v in me.vertices]; g0.evaluated_get(dg).to_mesh_clear()
for gname in ("jaw_24", "head_27", "PantherRibcageBone001Bone001Bone001Bone008_25", "PantherRibcageBone001Bone001Bone001Bone009_26"):
    gi = g0.vertex_groups[gname].index
    sel = [(P[v.index], w.weight) for v in g0.data.vertices for w in v.groups if w.group == gi and w.weight > 0.3]
    if sel:
        ps = [p for p, _ in sel]
        print(gname, len(sel), "x", round(min(p.x for p in ps), 3), round(max(p.x for p in ps), 3), "y", round(min(p.y for p in ps), 3), round(max(p.y for p in ps), 3), "z", round(min(p.z for p in ps), 3), round(max(p.z for p in ps), 3))
for c in cols: c.hide_viewport = vis[c.name]
