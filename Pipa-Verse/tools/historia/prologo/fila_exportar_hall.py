import bpy, os
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\Hall\Hall_Exposicao.glb"
bpy.ops.object.select_all(action="DESELECT")
sel = [o for o in bpy.data.collections["Hall_Exposicao"].all_objects]
for o in bpy.data.objects: o.hide_set(False)
for o in sel: o.select_set(True)
bpy.context.view_layer.objects.active = sel[0]
bpy.ops.export_scene.gltf(filepath=DEST, use_selection=True, export_apply=True, export_format="GLB", export_yup=True, export_lights=False, export_cameras=False)
print("exportado", len(sel), "objetos", round(os.path.getsize(DEST) / 1e6, 1), "MB")
