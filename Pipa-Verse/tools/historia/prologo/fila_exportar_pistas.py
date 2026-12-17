import bpy, os
D = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\Vila"
for o in bpy.data.objects: o.hide_set(False)
def exportar(raiz_nome, arq):
    bpy.ops.object.select_all(action="DESELECT")
    r = bpy.data.objects[raiz_nome]
    sel = [r] + list(r.children_recursive)
    for o in sel: o.select_set(True)
    bpy.context.view_layer.objects.active = r
    loc = r.location.copy(); r.location = (0, 0, 0)
    bpy.ops.export_scene.gltf(filepath=os.path.join(D, arq), use_selection=True, export_apply=True, export_format="GLB", export_yup=True)
    r.location = loc
    print(arq, len(sel), round(os.path.getsize(os.path.join(D, arq)) / 1e6, 1), "MB")
exportar("Varal_Vento", "Varal_Vento.glb")
exportar("Sacola_Fio", "Sacola_Fio.glb")
bpy.ops.object.select_all(action="DESELECT")
fs = [o for o in bpy.data.objects if o.name.startswith("Folha_Seca_")]
for o in fs: o.select_set(True)
bpy.context.view_layer.objects.active = fs[0]
bpy.ops.export_scene.gltf(filepath=os.path.join(D, "Folhas_Secas.glb"), use_selection=True, export_apply=True, export_format="GLB", export_yup=True)
print("folhas", len(fs))
