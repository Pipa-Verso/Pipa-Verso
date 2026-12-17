import bpy
from mathutils import Vector
def bb(o):
    pts=[]
    for d in [o]+list(o.children_recursive):
        if d.type=='MESH': pts+=[d.matrix_world@Vector(c) for c in d.bound_box]
    return [round(min(p[i] for p in pts),2) for i in range(3)],[round(max(p[i] for p in pts),2) for i in range(3)]
for n in ['Cama_Solteiro_Abajur','Janela','Porta','GuardaRoupa']:
    print(n, bb(bpy.data.objects[n]))
