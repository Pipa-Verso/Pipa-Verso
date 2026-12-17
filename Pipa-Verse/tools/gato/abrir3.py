import bpy, os
for cn in ("Gato_assado",):
    if cn in bpy.data.collections:
        for o in list(bpy.data.collections[cn].objects): bpy.data.objects.remove(o, do_unlink=True)
for cn in ("Gato_modelo", "Gato_modelo2", "Gato"): 
    if cn in bpy.data.collections: bpy.data.collections[cn].hide_viewport = True
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=r"D:\Pipa Verse\Pipa-Verse\tools\gato\gato_assado.glb")
novos = [o for o in bpy.data.objects if o not in antes]
col = bpy.data.collections.get("Gato_assado") or bpy.data.collections.new("Gato_assado")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
novos = [o for o in novos if o.type == 'MESH']
for o in novos:
    vs = [o.matrix_world @ v.co for v in o.data.vertices]; print(o.name, o.data.materials[0].name, "min", [round(min(v[i] for v in vs),2) for i in range(3)], "max", [round(max(v[i] for v in vs),2) for i in range(3)])
for v, nm in (("lado", "assado_lado"), ("tres4", "assado_tres4"), ("frente", "assado_frente"), ("cima", "assado_cima")):
    COL="Gato_assado"; VISTA=v; NOME=nm; OBJS=[o.name for o in novos if 'frip' in o.data.materials[0].name or 'eye' in o.data.materials[0].name.lower()]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
