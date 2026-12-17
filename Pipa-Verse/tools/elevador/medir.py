import bpy
from collections import defaultdict
for nome in ("Terreo_lojas", "Corpo.002", "Marquise.002", "Montantes", "CasaMaquinas.002"):
    o = bpy.data.objects[nome]; M = o.matrix_world; me = o.data
    print("==", nome, [m.name for m in me.materials])
    g = defaultdict(list)
    for p in me.polygons:
        n = (M.to_3x3() @ p.normal).normalized()
        vs = [M @ me.vertices[i].co for i in p.vertices]
        if nome in ("Terreo_lojas",) and not (n.y > 0.9): continue
        if nome in ("Corpo.002", "Marquise.002", "Montantes") and not (min(v.z for v in vs) < 5 and n.y > 0.5): continue
        if nome == "Montantes" and max(v.z for v in vs) > 6: continue
        g[(me.materials[p.material_index].name if me.materials else "-")].append((round(min(v.x for v in vs),2), round(max(v.x for v in vs),2), round(min(v.y for v in vs),2), round(min(v.z for v in vs),2), round(max(v.z for v in vs),2)))
    for k, l in g.items():
        l.sort(); print(" ", k, len(l), l[:14])
