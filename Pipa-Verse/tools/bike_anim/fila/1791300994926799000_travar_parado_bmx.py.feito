import bpy, shutil
a = bpy.data.actions["parado_bmx"]
old = bpy.data.actions.get("parado_bmx_APROVADA")
if old and old != a: bpy.data.actions.remove(old)
a.name = "parado_bmx_APROVADA"; a.use_fake_user = True; assert a.name == "parado_bmx_APROVADA"
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_parado_bmx_aprovada_2026-10-06.blend"))
print("travado", a.name)
