import bpy
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == "VIEW_3D"][0]
with bpy.context.temp_override(window=w, area=ar):
    if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
bpy.app.driver_namespace["tag_foto"] = "aro"
