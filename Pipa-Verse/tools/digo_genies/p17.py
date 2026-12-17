import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca', 'Referencia_Digo_atual']
foto.ver('fim_frente', C, 'frente', perto=((0.42, 0, 0.8), 3.6))
foto.ver('fim_34', ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca'], '34', perto=((0, 0, 0.8), 2.6))
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name in ('Foto', 'Molde')
for o in bpy.context.scene.collection.objects: o.hide_set(True)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'; r3.view_location = (0.42, 0, 0.85); r3.view_rotation = (0.7071, 0.7071, 0, 0); r3.view_distance = 3.4
bpy.ops.wm.save_mainfile()
import shutil; shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v4_pescoco_2026-10-29.blend'))
