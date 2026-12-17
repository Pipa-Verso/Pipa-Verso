import bpy, sys, importlib, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
bpy.data.objects['Digo_genies_10_cilios'].hide_set(True); bpy.data.objects['Digo_genies_10_cilios'].hide_render = True
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabelo', 'Referencia_Digo_atual']
foto.ver('a1_frente', C, 'frente', perto=((0.38, 0, 0.78), 3.1))
foto.ver('a1_34', C, '34', perto=((0.38, 0, 0.78), 3.1))
foto.ver('a1_cabeca', C, 'frente', perto=((0.37, 0, 1.38), 1.1))
foto.ver('a1_cabeca34', ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabelo'], '34', perto=((0, 0, 1.33), 0.75))
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name == 'Foto'
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'; r3.view_location = (0.38, 0, 0.85)
            r3.view_rotation = (0.7071, 0.7071, 0, 0); r3.view_distance = 3.4
bpy.ops.wm.save_mainfile()
import shutil; shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v1_2026-10-29.blend'))
