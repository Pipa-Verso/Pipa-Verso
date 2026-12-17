import bpy
A = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Animais Brasileiros\jaguar.glb"
sc = bpy.context.scene
def importar(nome, **kw):
    col = bpy.data.collections.get(nome)
    if col:
        for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    else: col = bpy.data.collections.new(nome); sc.collection.children.link(col)
    antes = set(bpy.data.objects); acs = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=A, **kw)
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    return col, novos
def medir(novos):
    ms = [o for o in novos if o.type == 'MESH' and len(o.data.vertices) > 100]; pior = 0
    for q in range(0, 353, 8):
        sc.frame_set(q); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
        for m in ms:
            me = m.evaluated_get(dg).to_mesh(); pior = max(pior, max((m.matrix_world @ v.co).length for v in me.vertices)); m.evaluated_get(dg).to_mesh_clear()
    return round(pior, 2)
for heur in ("TEMPERANCE", "FORTUNE", "BLENDER"):
    for guess in (False, True):
        col, novos = importar("JG_teste", bone_heuristic=heur, guess_original_bind_pose=guess)
        print(heur, "guess", guess, "-> maior distância", medir(novos))
col = bpy.data.collections["JG_teste"]
for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.data.collections.remove(col)
