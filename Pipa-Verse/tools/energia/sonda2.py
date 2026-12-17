import bpy
from mathutils import Vector
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Postes\brazilian_streetlight.glb")
novos = [o for o in bpy.data.objects if o not in antes]
col = bpy.data.collections.get("Energia_Modelo") or bpy.data.collections.new("Energia_Modelo")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
bpy.context.view_layer.update()
for o in novos:
    if o.type != 'MESH': print("nao-malha", o.name, o.type, o.parent.name if o.parent else None); continue
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector([min(c[i] for c in cs) for i in range(3)]); mx = Vector([max(c[i] for c in cs) for i in range(3)])
    print(o.name, "tam", tuple(round(v, 2) for v in mx - mn), "min", tuple(round(v, 2) for v in mn), "faces", len(o.data.polygons), [m.name for m in o.data.materials])
