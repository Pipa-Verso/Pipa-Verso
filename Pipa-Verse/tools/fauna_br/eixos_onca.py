import bpy
from mathutils import Vector
arm = bpy.data.objects["Onca_rig"]
for n in ("raiz", "pelve", "lombar", "torax", "pescoco", "cabeca", "braco.E", "coxa.E", "rabo1"):
    M = arm.data.bones[n].matrix_local.to_3x3()
    print(f"{n:8s} X {tuple(round(c,2) for c in M.col[0])} Y {tuple(round(c,2) for c in M.col[1])} Z {tuple(round(c,2) for c in M.col[2])} | pai {arm.data.bones[n].parent.name if arm.data.bones[n].parent else None}")
