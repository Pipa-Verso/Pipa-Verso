import bpy
from mathutils import Vector
def bb(o):
    pts=[o.matrix_world@Vector(c) for c in o.bound_box]
    return [round(min(p[i] for p in pts),3) for i in range(3)],[round(max(p[i] for p in pts),3) for i in range(3)]
for n in ("Parede_Porta","Parede_Fundo","Mesa_Pe2","Mesa_Pe3","Mesa_Tampo","GuardaRoupa"): print(n,bb(bpy.data.objects[n]), len(bpy.data.objects[n].data.vertices) if bpy.data.objects[n].type=='MESH' else '')
