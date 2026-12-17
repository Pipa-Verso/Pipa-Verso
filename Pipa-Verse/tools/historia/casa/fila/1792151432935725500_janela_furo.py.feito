# 16/10/2026 (Eduardo: "ela ta fora do buraco da janela"): o corte da parede estava 12 cm à esquerda do quadro da janela.
# Centraliza o corte no quadro (x e z), com o mesmo tamanho do quadro.
import bpy
from mathutils import Vector
O = bpy.data.objects
def bb(objs):
    pts = []
    for o in objs:
        if o.type == "MESH": pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])
c = O["Parede_Fundo_corte0"]
qa, qb = bb([O["Quadro001_Material #23_0"]])
ca, cb = bb([c])
c.location.x += (qa.x + qb.x) / 2 - (ca.x + cb.x) / 2
c.location.z += (qa.z + qb.z) / 2 - (ca.z + cb.z) / 2
bpy.context.view_layer.update()
ca, cb = bb([c])
print("quadro x", round(qa.x, 3), round(qb.x, 3), "z", round(qa.z, 3), round(qb.z, 3))
print("furo   x", round(ca.x, 3), round(cb.x, 3), "z", round(ca.z, 3), round(cb.z, 3))
