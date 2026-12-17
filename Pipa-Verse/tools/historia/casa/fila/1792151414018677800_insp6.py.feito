import bpy
from mathutils import Vector
O=bpy.data.objects
for n in ("Parede_Fundo","Janela"):
    o=O[n]; print(n, o.type, tuple(round(v,3) for v in o.location), tuple(round(v,3) for v in o.rotation_euler), tuple(round(v,3) for v in o.scale), [ (m.type, getattr(m,'object',None) and m.object.name) for m in getattr(o,'modifiers',[])])
for o in O:
    if o.parent and o.parent.name=="Janela" or o.name.startswith(("Vao","Furo","Janela")):
        pts=[o.matrix_world@Vector(c) for c in o.bound_box]
        print(' ',o.name,o.type,[round(min(p[i] for p in pts),3) for i in range(3)],[round(max(p[i] for p in pts),3) for i in range(3)], o.hide_viewport, o.display_type)
