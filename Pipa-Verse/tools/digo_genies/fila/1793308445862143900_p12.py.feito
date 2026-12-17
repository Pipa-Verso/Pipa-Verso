import bpy
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name in ('Foto', 'Molde')
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'; r3.view_location = (0.42, 0, 0.85); r3.view_rotation = (0.7071, 0.7071, 0, 0); r3.view_distance = 3.4
bpy.ops.wm.save_mainfile()
import shutil; shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v3_cabeca_meshy_2026-10-29.blend'))
