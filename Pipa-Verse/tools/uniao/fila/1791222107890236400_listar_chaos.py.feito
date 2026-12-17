import bpy, re
from mathutils import Vector
bpy.context.view_layer.update()
for c in bpy.data.collections["Reelo_City"].children:
    if not c.name.startswith("Bairro_"): continue
    print("==", c.name)
    for o in c.all_objects:
        if o.type != 'MESH' or not o.data.polygons: continue
        cs = [o.matrix_world @ Vector(b) for b in o.bound_box]
        dx = max(v.x for v in cs) - min(v.x for v in cs); dy = max(v.y for v in cs) - min(v.y for v in cs); dz = max(v.z for v in cs) - min(v.z for v in cs)
        mats = [m.name for m in o.data.materials if m]
        if dx * dy > 1500 and dz < 3:
            print(f"   {o.name[:34]:34s} {dx:6.0f} x {dy:6.0f} dz {dz:5.2f} faces {len(o.data.polygons):6d} mats {mats[:3]}")
