import bpy, os
# Arquivo novo do Parque Solto: limpa a cena padrão, ajusta unidades/viewport e salva
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections):
    bpy.data.collections.remove(c)
for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)
sc = bpy.context.scene
sc.name = "Parque_Solto"
sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'MATERIAL'
sc.display.shading.show_shadows = False; sc.display.shading.show_cavity = False
sc.render.resolution_x = 1600; sc.render.resolution_y = 900; sc.render.resolution_percentage = 100
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            for s in a.spaces:
                if s.type == 'VIEW_3D':
                    s.shading.type = 'SOLID'; s.shading.color_type = 'MATERIAL'; s.shading.light = 'STUDIO'
                    s.shading.show_shadows = False; s.shading.show_cavity = False
                    s.overlay.show_relationship_lines = False
                    s.clip_end = 5000
pasta = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Parque Solto"
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(pasta, "Parque_Solto.blend"))
print("salvo", bpy.data.filepath, bpy.app.version_string)
