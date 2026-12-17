import bpy, shutil
A = globals().get("ACAO", "cap_andar"); ARM = globals().get("ARM", "Capivara_rig"); TAG = globals().get("TAG", "capivara_andar")
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
a = bpy.data.actions[A]; ap = a.copy(); ap.name = A + "_APROVADA"; ap.use_fake_user = True
bpy.data.objects[ARM].animation_data.action = ap; bpy.data.actions.remove(a)
bpy.ops.wm.save_mainfile(); f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", f"_{TAG}_aprovada_2026-10-09.blend"))
print(sorted(x.name for x in bpy.data.actions if x.name.endswith("APROVADA")))
