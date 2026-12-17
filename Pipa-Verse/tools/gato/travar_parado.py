import bpy, shutil
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
a = bpy.data.actions["parado"]; ap = a.copy(); ap.name = "parado_APROVADA"; ap.use_fake_user = True
bpy.data.objects["Gato_rig"].animation_data.action = ap; bpy.data.actions.remove(a)
bpy.ops.wm.save_mainfile(); f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", "_parado_aprovada_2026-10-08.blend"))
print([x.name for x in bpy.data.actions])
