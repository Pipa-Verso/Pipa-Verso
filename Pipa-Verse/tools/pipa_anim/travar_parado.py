import bpy, shutil
old = bpy.data.actions.get("empinar_parado_APROVADA")
if old: bpy.data.actions.remove(old)
a = bpy.data.actions["empinar_parado"]; a.name = "empinar_parado_APROVADA"; a.use_fake_user = True
la = bpy.data.actions.get("linha_empinar_parado")
if la: la.name = "linha_empinar_parado_APROVADA"; la.use_fake_user = True
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_empinar_parado_aprovada_2026-10-05.blend"))
print("travado", a.name)
