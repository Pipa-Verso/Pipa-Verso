import bpy
from mathutils import Vector
for o in sorted(bpy.data.objects, key=lambda o: o.name):
    if o.type != "MESH": continue
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    print(o.name, [round(min(p[i] for p in pts), 2) for i in range(3)], [round(max(p[i] for p in pts), 2) for i in range(3)], len(o.data.vertices), [m.name for m in o.data.materials][:3])
