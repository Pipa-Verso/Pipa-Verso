import bpy
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
sc = bpy.context.scene; sc.unit_settings.system = 'METRIC'
for a in bpy.context.window_manager.windows[0].screen.areas:
    if a.type == 'VIEW_3D':
        for s in a.spaces:
            if s.type == 'VIEW_3D':
                s.clip_end = 20000; s.overlay.show_relationship_lines = False; s.shading.type = 'SOLID'; s.shading.color_type = 'MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Reelo_City.blend")
print("criado", bpy.data.filepath)
