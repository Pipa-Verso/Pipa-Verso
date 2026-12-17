import bpy
from mathutils import Vector
for o in bpy.data.objects:
    if o.type != 'MESH': continue
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    zmax = max(p.z for p in bb); xm = sum(p.x for p in bb) / 8
    lc = [c.name for c in o.users_collection]
    vis = o.visible_get()
    if zmax > 1.3: print(o.name, 'visível' if vis else 'escondido', 'render' if not o.hide_render else '-', lc, 'x', round(xm, 2), 'zmax', round(zmax, 2))
