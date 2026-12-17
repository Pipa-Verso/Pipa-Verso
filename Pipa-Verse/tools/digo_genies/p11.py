import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import cabeca_meshy as CM, foto; importlib.reload(CM); importlib.reload(foto)
print(CM.fazer())
ref = [o for o in bpy.data.collections['Referencia_Digo_atual'].objects if o.parent is None][0]; ref.location.x = 0.85; ref.scale = (0.948,) * 3
bpy.context.view_layer.update()
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca', 'Referencia_Digo_atual']
foto.ver('ap5_frente', C, 'frente', perto=((0.42, 0, 0.8), 3.6))
foto.ver('ap5_34', C, '34', perto=((0.42, 0, 0.8), 3.6))
foto.ver('ap5_cabeca', ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca'], '34', perto=((0, 0.02, 1.33), 0.8))
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name in ('Foto', 'Molde')
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'; r3.view_location = (0.42, 0, 0.8); r3.view_rotation = (0.7071, 0.7071, 0, 0); r3.view_distance = 3.6
bpy.ops.wm.save_mainfile()
import shutil; shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v2_cabeca_2026-10-29.blend'))
