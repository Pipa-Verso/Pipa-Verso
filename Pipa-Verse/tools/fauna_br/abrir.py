# Arquivo novo com os 5 bichos (cada um na sua coleção), salvo em Animacoes/Blender/fauna_brasileira.blend
import bpy, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; A = os.path.join(RAIZ, "Elementos Cenario", "Animais Brasileiros")
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
ARQ = {"Capivara": "capybara_profile.glb", "Quati": "coati.glb", "Gamba": os.path.join("Gamba", "Possum.gltf"), "Tatu": "tatu.glb", "Onca": "onça pintada.glb"}
for nome, f in ARQ.items():
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(A, f))
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new(nome); bpy.context.scene.collection.children.link(col)
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    dg = bpy.context.evaluated_depsgraph_get(); mn = [1e9] * 3; mx = [-1e9] * 3; nv = 0
    for o in novos:
        if o.type != 'MESH': continue
        me = o.evaluated_get(dg).to_mesh(); nv += len(me.vertices)
        for v in me.vertices:
            w = o.matrix_world @ v.co
            for i in range(3): mn[i] = min(mn[i], w[i]); mx[i] = max(mx[i], w[i])
        o.evaluated_get(dg).to_mesh_clear()
    print(f"{nome}: {len(novos)} objetos, {nv} vértices, tamanho {[round(mx[i] - mn[i], 3) for i in range(3)]}, min {[round(x, 3) for x in mn]}")
print("ações:", [a.name for a in bpy.data.actions])
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, "Animacoes", "Blender", "fauna_brasileira.blend"))
