import bpy, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
pass
col = bpy.data.collections["Bau_Loja"]
bpy.ops.object.select_all(action="DESELECT")
for o in col.objects: o.select_set(True)
bpy.context.view_layer.objects.active = col.objects[0]
out = os.path.join(RAIZ, "tools", "loja", "bau", "unity", "Bau_Loja.glb")
bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", use_selection=True, export_apply=True, export_materials="PLACEHOLDER")
print("exportado", os.path.getsize(out) // 1024, "KB;", len(col.objects), "objetos;", sum(len(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.polygons) for o in col.objects if o.type == "MESH"), "faces")
