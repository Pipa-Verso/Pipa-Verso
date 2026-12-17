import bpy, shutil
a = bpy.data.actions["andar"]; ap = a.copy(); ap.name = "andar_APROVADA"; ap.use_fake_user = True
bpy.data.objects["Galinha_rig"].animation_data.action = ap
bpy.ops.screen.animation_cancel(restore_frame=True) if bpy.context.screen and bpy.context.screen.is_animation_playing else None
bpy.data.actions.remove(a)
bpy.ops.wm.save_mainfile()
f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", "_andar_aprovada_2026-10-06.blend"))
print([x.name for x in bpy.data.actions if not x.name.startswith("chicken")])
