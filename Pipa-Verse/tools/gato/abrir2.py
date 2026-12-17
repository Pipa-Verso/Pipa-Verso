import bpy, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
for c in ("Gato_modelo2",):
    if c in bpy.data.collections:
        for o in list(bpy.data.collections[c].objects): bpy.data.objects.remove(o, do_unlink=True)
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=os.path.join(RAIZ, "Elementos Cenario", "Gatos", "Gato 1.glb"), guess_original_bind_pose=False)
novos = [o for o in bpy.data.objects if o not in antes]
col = bpy.data.collections.get("Gato_modelo2") or bpy.data.collections.new("Gato_modelo2")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
bpy.data.collections["Gato_modelo"].hide_viewport = True
dg = bpy.context.evaluated_depsgraph_get()
for o in novos:
    if o.type == 'MESH':
        me = o.evaluated_get(dg).to_mesh(); vs = [o.matrix_world @ v.co for v in me.vertices]
        print(o.name, len(vs), "min", [round(min(v[i] for v in vs), 3) for i in range(3)], "max", [round(max(v[i] for v in vs), 3) for i in range(3)]); o.evaluated_get(dg).to_mesh_clear()
