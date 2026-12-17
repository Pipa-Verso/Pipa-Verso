import bpy, shutil
a = bpy.data.actions["montar_bike"]
old = bpy.data.actions.get("montar_bike_APROVADA")
if old and old != a: bpy.data.actions.remove(old)
a.name = "montar_bike_APROVADA"; a.use_fake_user = True; assert a.name == "montar_bike_APROVADA"
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_montar_aprovada_2026-10-06.blend"))
print("travado", a.name)
