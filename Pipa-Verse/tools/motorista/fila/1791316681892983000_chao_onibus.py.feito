import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
G.hide_set(True); bpy.data.objects["Default"].hide_set(True)
for x in (0.556, 0.672, 0.923, 1.06):
    l = []
    for y in (-4.45, -4.55, -4.62, -4.70, -4.78, -4.86):
        ok, p, n, i, ob, M = sc.ray_cast(dg, O + Vector((x, y, 1.6)), Vector((0, 0, -1)))
        l.append(f"y{y}:{round(p.z,3) if ok else None}/{ob.name[:12] if ok else ''}")
    print("x", x, l)
G.hide_set(False); bpy.data.objects["Default"].hide_set(False)
