import bpy
from mathutils import Vector
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=r"D:/Pipa Verse/Pipa-Verse/Objetos dos npcs/coca_cola_soda_can.glb")
novos = [o for o in bpy.data.objects if o not in antes]
malhas = [o for o in novos if o.type == 'MESH']
bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in malhas for c in o.bound_box]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
tam = mx - mn; print("tamanho", tuple(round(x, 3) for x in tam), "malhas", [o.name for o in malhas])
raiz = bpy.data.objects.new('Lata', None); bpy.context.scene.collection.objects.link(raiz); raiz.empty_display_size = 0.05
raiz.location = (mn + mx) / 2; bpy.context.view_layer.update()
for o in malhas:
    mw = o.matrix_world.copy(); o.parent = raiz; o.matrix_parent_inverse = raiz.matrix_world.inverted(); o.matrix_world = mw
for o in novos:
    if o.type != 'MESH': bpy.data.objects.remove(o)
# eixo da lata = maior dimensão; leva para o Z local do empty
eixo = max(range(3), key=lambda i: tam[i]); print("eixo comprido", "XYZ"[eixo])
raiz.location = (0, 0, 0)
print("altura bruta", round(tam[eixo], 4), "diâmetro bruto", round(sorted(tam)[1], 4))
