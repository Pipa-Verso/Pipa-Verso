import bpy
from mathutils import Vector, Matrix
sk = bpy.data.objects['Sketchfab_model']
malhas = [o for o in bpy.data.objects if o.type == 'MESH' and o.name in ('Object_4', 'Object_5', 'Object_6')]
bpy.context.view_layer.update()
def caixa(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx
mn, mx = caixa(malhas); tam = mx - mn
print("mundo antes:", tuple(round(x, 4) for x in tam))
eixo_long = max(range(3), key=lambda i: tam[i]); esc = 0.150 / tam[eixo_long]
centro = (mn + mx) / 2
raiz = bpy.data.objects.new('Celular', None); bpy.context.scene.collection.objects.link(raiz)
raiz.empty_display_size = 0.05; raiz.location = centro
bpy.context.view_layer.update()
for o in malhas:
    mw = o.matrix_world.copy(); o.parent = raiz; o.matrix_parent_inverse = raiz.matrix_world.inverted(); o.matrix_world = mw
raiz.scale = (esc, esc, esc); raiz.location = (0, 0, 0)
bpy.context.view_layer.update()
for n in ('Sketchfab_model', 'root', 'GLTF_SceneRootNode', 'standard_phone_0'):
    if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])
mn, mx = caixa(malhas); print("mundo depois:", tuple(round(x, 4) for x in (mx - mn)), "centro", tuple(round(x, 4) for x in (mn + mx) / 2))
# lado da tela: centro do Object_5 (tela) em relação ao centro do corpo (Object_4), nos eixos do empty
inv = raiz.matrix_world.inverted()
c4 = sum((inv @ (bpy.data.objects['Object_4'].matrix_world @ Vector(c)) for c in bpy.data.objects['Object_4'].bound_box), Vector()) / 8
c5 = sum((inv @ (bpy.data.objects['Object_5'].matrix_world @ Vector(c)) for c in bpy.data.objects['Object_5'].bound_box), Vector()) / 8
mn_l = [min((inv @ (o.matrix_world @ Vector(c)))[i] for o in malhas for c in o.bound_box) for i in range(3)]
mx_l = [max((inv @ (o.matrix_world @ Vector(c)))[i] for o in malhas for c in o.bound_box) for i in range(3)]
print("local min", [round(x, 3) for x in mn_l], "max", [round(x, 3) for x in mx_l])
print("tela - corpo (local):", tuple(round(x, 4) for x in (c5 - c4)))
