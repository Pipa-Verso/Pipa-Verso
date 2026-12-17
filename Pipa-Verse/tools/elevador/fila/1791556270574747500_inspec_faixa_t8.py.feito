import bpy, math
from mathutils import Vector
c = Vector((449.26, 369.965))
for nome in [o.name for o in bpy.data.objects if o.get("torre") == "T8" and o.type == 'MESH' and o.visible_get()]:
    o = bpy.data.objects[nome]; me = o.data; M = o.matrix_world
    achadas = {}
    for p in me.polygons:
        q = M @ p.center
        ang = math.degrees(math.atan2(q.y - c.y, q.x - c.x))
        if 80 < ang < 100 and q.z > 5.0:
            m = me.materials[p.material_index].name if me.materials else "-"
            vs = [M @ me.vertices[i].co for i in p.vertices]
            achadas.setdefault(m, []).append((round(min(v.x for v in vs), 2), round(max(v.x for v in vs), 2), round(min(v.y for v in vs), 2), round(max(v.y for v in vs), 2), round(min(v.z for v in vs), 1), round(max(v.z for v in vs), 1)))
    for m, l in achadas.items():
        l.sort(key=lambda x: x[4]); print(nome, m, len(l), l[:6])
