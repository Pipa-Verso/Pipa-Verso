import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            with bpy.context.temp_override(window=w, area=a):
                if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
print("parado")
