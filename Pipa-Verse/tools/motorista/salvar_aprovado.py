import bpy, shutil
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette").lower()
n = 0
for a in list(bpy.data.actions):
    if a.name.endswith("_" + CARRO) and not a.name.endswith("_APROVADA"):
        c = a.copy(); c.name = a.name + "_APROVADA"; c.use_fake_user = True; n += 1
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", f"_{CARRO}_APROVADA_2026-10-06.blend"))
print("cópias _APROVADA:", n)
