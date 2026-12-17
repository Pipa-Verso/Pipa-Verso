import bpy
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
with bpy.context.temp_override(window=w, area=area):
    if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
for n in ("mergulho_na_agua", "parado_submerso"):
    a = bpy.data.actions[n]; a.name = n + "_APROVADA"; a.use_fake_user = True; print("travado:", a.name)
bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile(); print("salvo", bpy.data.filepath)
