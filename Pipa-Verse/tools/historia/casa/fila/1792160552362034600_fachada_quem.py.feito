import bpy
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
for x in (-40.6, -40.4, -40.2, -39.0, -38.8, -38.6):
    for z in (0.05, 1.0, 2.0):
        ok, loc, n, i, o, m = bpy.context.scene.ray_cast(dg, Vector((x, 57.0, z)), Vector((0, -1, 0)), distance=5)
        print(x, z, o.name if ok else "-", round(loc.y, 2) if ok else "")
