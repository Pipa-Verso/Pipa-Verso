import bpy
sc = bpy.context.scene
if bpy.ops.screen.animation_cancel.poll(): pass
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
with bpy.context.temp_override(window=w, area=area):
    if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
a = bpy.data.actions["boiar"]; a.name = "boiar_APROVADA"; a.use_fake_user = True
bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile()
print("travado:", a.name, "salvo", bpy.data.filepath)
