import bpy
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
for (x, y) in [(-25.1, 45.99), (-25.1, 44.5), (-20, 45.5), (-28, 46)]:
    o = Vector((x, y, 20)); hits = []
    for _ in range(6):
        ok, loc, n, i, ob, mt = bpy.context.scene.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: break
        if not ob.name.startswith("OF_"): hits.append((ob.name, round(loc.z, 2)))
        o = loc + Vector((0, 0, -0.01))
    print((x, y), hits)
