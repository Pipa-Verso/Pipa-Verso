import bpy, shutil
a = bpy.data.actions["correr"]; a.name = "correr_APROVADA"; a.use_fake_user = True
bpy.data.objects["Gato_rig"].animation_data.action = a
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace("gato.blend", "gato_correr_aprovada_2026-10-28.blend"))
print(sorted(x.name for x in bpy.data.actions if not x.name.startswith("chicken")))
