import bpy
from mathutils import Vector
def bb(o):
    pts=[]
    for d in [o]+list(o.children_recursive):
        if d.type=='MESH': pts+=[d.matrix_world@Vector(c) for c in d.bound_box]
    return [round(min(p[i] for p in pts),2) for i in range(3)],[round(max(p[i] for p in pts),2) for i in range(3)] if pts else None
for o in bpy.data.collections['Quarto_Crianca'].all_objects:
    if o.parent is None:
        b=bb(o)
        if b and b[1][1]>2.4 and b[0][0]>0.9 and b[1][0]<2.4: print(o.name,b)
c=bpy.data.objects['Cama_Solteiro_Abajur']
for d in c.children: print(' cama>',d.name,bb(d))
