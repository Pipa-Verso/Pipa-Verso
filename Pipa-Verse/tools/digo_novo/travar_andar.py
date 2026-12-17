import bpy, shutil
a = bpy.data.actions["digo_andar"]; a.name = "digo_andar_APROVADA"; a.use_fake_user = True
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_andar_aprovado_2026-10-09.blend"))
print("ok", a.name)
