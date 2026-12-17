import bpy, shutil
for nome in ("planar", "pipa_planar"):
    old = bpy.data.actions.get(nome + "_APROVADA")
    if old: bpy.data.actions.remove(old)
    a = bpy.data.actions[nome]; a.name = nome + "_APROVADA"; a.use_fake_user = True
me = bpy.data.objects["pipa_planar"].data; me.name = "pipa_planar_APROVADA"; me.use_fake_user = True
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_planar_aprovada_2026-10-05.blend"))
print("travado", [a.name for a in bpy.data.actions if "planar" in a.name])
