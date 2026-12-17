import bpy, os
D = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Veiculos\Semaforo"; os.makedirs(D, exist_ok=True)
raiz = bpy.data.objects["Semaforo"]; antes = raiz.location.copy(); raiz.location = (0, 0, 0); bpy.context.view_layer.update()
for o in bpy.context.selected_objects: o.select_set(False)
for o in bpy.data.collections["Semaforo"].all_objects: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.join(D, "Semaforo.glb"), export_format='GLB', use_selection=True, export_animations=False, export_yup=True)
raiz.location = antes; bpy.ops.wm.save_mainfile(); print("semáforo exportado", os.path.getsize(os.path.join(D, "Semaforo.glb")))
