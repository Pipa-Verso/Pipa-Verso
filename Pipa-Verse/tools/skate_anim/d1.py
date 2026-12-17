import bpy
SK=bpy.data.objects['Skate']
print("SK parent", SK.parent, "loc", tuple(round(x,3) for x in SK.location))
for o in SK.children_recursive: print(o.name, o.type, len(o.data.vertices) if o.type=='MESH' else '', o.parent.name)
from mathutils import Matrix, Vector
M0=Matrix(SK['SK_M0'])
for o in SK.children_recursive:
    if o.type!='MESH': continue
    Mi=(SK.matrix_world@M0.inverted()).inverted()
    ps=[Mi@(o.matrix_world@Vector(c)) for c in o.bound_box]
    print(o.name, "bbox(local deck)", [round(min(p[i] for p in ps),3) for i in range(3)], [round(max(p[i] for p in ps),3) for i in range(3)])
G=bpy.data.objects['Genies']; print("G parent", G.parent, G.rotation_mode, SK.rotation_mode)
print([a.name for a in bpy.data.actions if not a.name.endswith('_skate')])
