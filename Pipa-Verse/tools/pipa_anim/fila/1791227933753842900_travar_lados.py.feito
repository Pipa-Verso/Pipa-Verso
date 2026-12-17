import bpy, shutil
old = bpy.data.actions.get("empinar_lados_APROVADA")
if old: bpy.data.actions.remove(old)
a = bpy.data.actions["empinar_lados"]; a.name = "empinar_lados_APROVADA"; a.use_fake_user = True
la = bpy.data.actions.get("linha_empinar_lados")
if la: la.name = "linha_empinar_lados_APROVADA"; la.use_fake_user = True
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_empinar_lados_aprovada_2026-10-05.blend"))
print("travado", a.name)
