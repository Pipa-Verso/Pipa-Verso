import bpy, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, "cenarios", "Lojas", "Carretel_Vazio_APROVADO_2026-10-19.blend"), copy=True)
col = bpy.data.collections["Carretel_Vazio"]
bpy.ops.object.select_all(action="DESELECT")
for o in col.all_objects: o.select_set(True)
bpy.context.view_layer.objects.active = bpy.data.objects["Carretel_madeira"]
out = os.path.join(RAIZ, "tools", "loja", "bau", "unity", "Carretel_Vazio.glb")
bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", use_selection=True, export_apply=True, export_materials="EXPORT")
print("exportado", os.path.getsize(out) // 1024, "KB")
