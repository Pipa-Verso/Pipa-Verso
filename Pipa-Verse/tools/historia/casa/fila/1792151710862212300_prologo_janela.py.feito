# 16/10/2026: no quarto da criança do Prólogo o furo da janela também estava fora do quadro — centraliza o corte no quadro.
import bpy
from mathutils import Vector
O = bpy.data.objects
def bb(objs):
    pts = []
    for o in objs:
        if o.type == "MESH": pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])
for o in O:
    if "_corte" in o.name: print("corte", o.name, [round(v,3) for v in bb([o])[0]], [round(v,3) for v in bb([o])[1]])
q = [o for o in O if o.name.startswith("Quadro") and o.type == "MESH"]
for o in q: print("quadro", o.name, [round(v,3) for v in bb([o])[0]], [round(v,3) for v in bb([o])[1]])
