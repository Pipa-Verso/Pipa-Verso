import bpy, shutil
a = bpy.data.actions["pedalar_bmx"]
old = bpy.data.actions.get("pedalar_bmx_APROVADA")
if old and old != a: bpy.data.actions.remove(old)
a.name = "pedalar_bmx_APROVADA"; a.use_fake_user = True; assert a.name == "pedalar_bmx_APROVADA"
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_pedalar_bmx_aprovada_2026-10-06.blend"))
print("travado", a.name)
