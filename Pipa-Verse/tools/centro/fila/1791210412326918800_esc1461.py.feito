import bpy
from mathutils import Vector
for n in ("Escada_1461", "Corrimao_1461", "Escada_1466"):
    me = bpy.data.meshes[n]; vs = [v.co for v in me.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    print(n, "min", tuple(round(x, 3) for x in mn), "max", tuple(round(x, 3) for x in mx), "faces", len(me.polygons))
    if n.startswith("Escada"):
        # faces horizontais voltadas para cima = pisos dos degraus/patamares
        pisos = []
        for p in me.polygons:
            if p.normal.z > 0.9:
                c = p.center; xs = [me.vertices[i].co.x for i in p.vertices]; ys = [me.vertices[i].co.y for i in p.vertices]
                pisos.append((round(c.z, 4), round(min(xs), 2), round(max(xs), 2), round(min(ys), 2), round(max(ys), 2)))
        pisos.sort()
        for q in pisos: print("   piso z", q)
