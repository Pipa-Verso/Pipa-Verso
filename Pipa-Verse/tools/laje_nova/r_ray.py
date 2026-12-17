import bpy
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
for px, py in ((1040, 258), (1000, 272), (960, 288), (930, 296), (1090, 246)):
    x, y = (px - 768) * 0.15, (512 - py) * 0.15
    o = Vector((x, y, 60)); hits = []
    for _ in range(5):
        ok, loc, nrm, idx, ob, mw = bpy.context.scene.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: break
        hits.append((ob.name, round(loc.z, 3))); o = loc - Vector((0, 0, 0.002))
    print((px, py), hits)
for n in ("Asfalto", "Calcadas", "Patamar_Alto"):
    ob = bpy.data.objects.get(n); print(n, ob and len(ob.data.polygons))
