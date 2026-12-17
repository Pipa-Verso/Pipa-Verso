import bpy
from mathutils import Vector
col = bpy.data.collections["Onibus_town"]
for o in sorted(col.all_objects, key=lambda o: o.name):
    if o.type != "MESH": print(o.name, o.type, [round(x,3) for x in o.scale], o.parent.name if o.parent else None); continue
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    print(f"{o.name:16s} x[{mn.x:7.1f},{mx.x:7.1f}] y[{mn.y:6.1f},{mx.y:6.1f}] z[{mn.z:5.1f},{mx.z:5.1f}] {len(o.data.polygons):5d}f", [m.name for m in o.data.materials])
