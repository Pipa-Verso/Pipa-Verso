import bpy, re, shutil
K = bpy.data.objects["pipa_planar"]
errada = bpy.data.actions["pipa_planar_APROVADA"]; bpy.data.actions.remove(errada)
certa = bpy.data.actions["pipa_planar.014"]; certa.name = "pipa_planar_APROVADA"; certa.use_fake_user = True
K.animation_data.action = certa
if K.animation_data.action_slot is None: K.animation_data.action_slot = certa.slots[0]
for a in [a for a in bpy.data.actions if re.fullmatch(r"pipa_planar\.\d+", a.name)]: bpy.data.actions.remove(a)
bpy.data.objects["Genies"].animation_data.action = bpy.data.actions["planar_APROVADA"]
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_planar_aprovada_corrigida_2026-10-05.blend"))
print("ok", [a.name for a in bpy.data.actions if "planar" in a.name])
