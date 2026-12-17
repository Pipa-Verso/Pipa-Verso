import bpy
from mathutils import Vector
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            r3 = a.spaces[0].region_3d
            r3.view_location = Vector((0, 0, 1.22)); r3.view_distance = 0.45
            a.tag_redraw()
            def tirar():
                with bpy.context.temp_override(window=w, area=a):
                    bpy.ops.screen.screenshot_area(filepath=r"D:/Pipa Verse/Pipa-Verse/tools/roupas/fotos/dbg_zoom_gola.png")
                return None
            bpy.app.timers.register(tirar, first_interval=4.0)
