import bpy
from mathutils import Vector
for nome in ("Chevette", "Kia", "Fusca"):
    for o in bpy.data.objects:
        if o.name.startswith(nome + "_") and ("Roda" in o.name or "Pivo" in o.name or "Volante" in o.name):
            vs = [o.matrix_world @ v.co for v in o.data.vertices] if o.type == "MESH" else [o.matrix_world.translation]
            c = sum(vs, Vector()) / len(vs)
            print(o.name, o.type, o.parent.name if o.parent else None, [round(x, 2) for x in c], len(vs))
