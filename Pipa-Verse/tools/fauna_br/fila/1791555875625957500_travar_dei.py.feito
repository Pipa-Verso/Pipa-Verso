import bpy, shutil
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
arm = bpy.data.objects["Capivara_rig"]; ad = arm.animation_data
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
for n in ("cap_deitar", "cap_deitado"):
    a = bpy.data.actions[n]; ap = a.copy(); ap.name = n + "_APROVADA"; ap.use_fake_user = True; bpy.data.actions.remove(a)
ad.action = bpy.data.actions["cap_parado_APROVADA"]
bpy.ops.wm.save_mainfile(); f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", "_capivara_deitar_aprovada_2026-10-09.blend"))
print(sorted(x.name for x in bpy.data.actions if x.name.endswith("APROVADA")))
