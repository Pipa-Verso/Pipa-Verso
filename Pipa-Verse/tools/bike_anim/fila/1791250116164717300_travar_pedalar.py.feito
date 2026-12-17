import bpy, shutil, math
G = bpy.data.objects["Genies"]
a = bpy.data.actions["pedalar"]
old = bpy.data.actions.get("pedalar_APROVADA")
if old and old != a: bpy.data.actions.remove(old)
a.name = "pedalar_APROVADA"; a.use_fake_user = True; assert a.name == "pedalar_APROVADA"
G.animation_data.action = a
for n in ("Crankset", "Pendal_Left", "Pendal_R", "Rear_Wheel", "Front_Wheel"):
    o = bpy.data.objects[n]; ac = o.animation_data.action
    novo = ("pedivela_" if n in ("Crankset", "Pendal_Left", "Pendal_R") else "roda_") + n + "_APROVADA"
    ol = bpy.data.actions.get(novo)
    if ol and ol != ac: bpy.data.actions.remove(ol)
    ac.name = novo; ac.use_fake_user = True; print(n, "->", ac.name)
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_pedalar_aprovada_2026-10-05.blend"))
print("travado:", sorted(x.name for x in bpy.data.actions if "APROVADA" in x.name and any(k in x.name for k in ("pedal", "pedivela", "roda"))))
