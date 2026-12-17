import bpy, shutil
a = bpy.data.actions["bicar"]; ap = a.copy(); ap.name = "bicar_APROVADA"; ap.use_fake_user = True
bpy.data.objects["Galinha_rig"].animation_data.action = ap; bpy.data.actions.remove(a)
bpy.ops.wm.save_mainfile(); f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", "_bicar_aprovada_2026-10-06.blend"))
print([x.name for x in bpy.data.actions if not x.name.startswith("chicken")])
