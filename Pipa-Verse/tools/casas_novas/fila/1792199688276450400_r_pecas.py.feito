# Lista as peças de cada CASA_ com tamanho/posição (mundo) para achar sobras e medir portas.
import bpy
from mathutils import Vector

for raiz in sorted([o for o in bpy.data.objects if o.name.startswith("CASA_")], key=lambda o: o.name):
    print("=====", raiz.name, "escala", round(raiz.scale.x, 4))
    linhas = []
    for o in raiz.children_recursive:
        if o.type != 'MESH': continue
        ps = [o.matrix_world @ Vector(c) for c in o.bound_box]
        lo = Vector(map(min, *ps)) if False else Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps)))
        hi = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps)))
        t = hi - lo
        linhas.append((max(t), o.name, [round(v, 2) for v in t], [round(v, 2) for v in lo - raiz.location], len(o.data.polygons),
                       [s.material.name for s in o.material_slots if s.material][:2]))
    linhas.sort(reverse=True)
    for l in linhas[:8]:
        print("  %-45s tam %-22s min %-24s faces %7d %s" % (l[1][:45], l[2], l[3], l[4], l[5]))
    for l in linhas:
        if any(k in l[1].lower() for k in ("door", "porta", "portao", "puerta")):
            print("  PORTA %-40s tam %s min %s" % (l[1][:40], l[2], l[3]))
    print("  total peças", len(linhas))
