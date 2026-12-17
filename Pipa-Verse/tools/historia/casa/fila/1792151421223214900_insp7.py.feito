import bpy
from mathutils import Vector
O=bpy.data.objects
def bb(objs):
    pts=[]
    for o in objs:
        if o.type=='MESH': pts+=[o.matrix_world@Vector(c) for c in o.bound_box]
    return [round(min(p[i] for p in pts),3) for i in range(3)],[round(max(p[i] for p in pts),3) for i in range(3)]
c=O["Parede_Fundo_corte0"]; print("corte", bb([c]), c.hide_viewport, c.hide_get())
j=O["Janela"]; ms=[d for d in j.children_recursive if d.type=='MESH']
print("janela", bb(ms), len(ms))
for d in ms: print('  ',d.name, bb([d]))
