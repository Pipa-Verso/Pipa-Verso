import bpy, shutil
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
col = bpy.data.collections["Jaguar"]; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
for n in globals().get("NOMES", ("jg_parado_a", "jg_espreguicar", "jg_parado_b")):
    a = bpy.data.actions[n]; ap = a.copy(); ap.name = n + "_APROVADA"; ap.use_fake_user = True; bpy.data.actions.remove(a)
[arm.animation_data.nla_tracks.remove(tr) for tr in list(arm.animation_data.nla_tracks)]; arm.animation_data.action = bpy.data.actions["jg_parado_a_APROVADA"]
bpy.ops.wm.save_mainfile(); f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", "_" + globals().get("TAG", "jaguar_parados") + "_aprovada_2026-10-09.blend"))
print(sorted(x.name for x in bpy.data.actions if x.name.startswith("jg_")))
