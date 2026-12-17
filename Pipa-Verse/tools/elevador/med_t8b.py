import bpy, math
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
c = Vector((449.26, 369.965))
for ang in range(0, 360, 30):
    a = math.radians(ang); d = Vector((math.cos(a), math.sin(a)))
    perfil = []
    for k in range(0, 1100, 2):
        r = k * 0.01; p = c + d * r
        ok, loc, n, i, ob, _ = bpy.context.scene.ray_cast(dg, Vector((p.x, p.y, 120)), Vector((0, 0, -1)))
        perfil.append((r, round(loc.z, 2) if ok else None, ob.name if ok else None))
    tambor = max((r for r, z, o in perfil if z and z > 75.0), default=None)
    parap = [r for r, z, o in perfil if z and 74.3 < z < 74.8]
    laje = [r for r, z, o in perfil if z and 73.5 < z < 73.8]
    print(ang, "tambor até", tambor, "| laje de", min(laje) if laje else None, "a", max(laje) if laje else None, "| parapeito de", min(parap) if parap else None, "a", max(parap) if parap else None)
