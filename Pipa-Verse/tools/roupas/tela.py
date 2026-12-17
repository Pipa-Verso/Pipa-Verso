# foto da área 3D do Blender como o Eduardo está vendo agora (sem mexer na vista)
import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            r3 = a.spaces[0].region_3d
            print('vista', r3.view_perspective, tuple(round(x, 3) for x in r3.view_location), round(r3.view_distance, 3), tuple(round(x, 3) for x in r3.view_rotation))
            with bpy.context.temp_override(window=w, area=a):
                bpy.ops.screen.screenshot_area(filepath=r"D:/Pipa Verse/Pipa-Verse/tools/roupas/fotos/tela_eduardo.png")
            print('sel', [o.name for o in bpy.context.selected_objects], 'ativo', bpy.context.view_layer.objects.active.name if bpy.context.view_layer.objects.active else None, 'modo', bpy.context.mode)
