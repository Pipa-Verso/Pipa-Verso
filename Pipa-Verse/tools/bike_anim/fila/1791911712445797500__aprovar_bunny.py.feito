import bpy, shutil
for src, dst in (("bmx_bunnyhop", "bmx_bunnyhop_APROVADA"), ("bmx_bunnyhop_bike", "bmx_bunnyhop_bike_APROVADA")):
    a = bpy.data.actions.get(dst)
    if a: bpy.data.actions.remove(a)
    c = bpy.data.actions[src].copy(); c.name = dst; c.use_fake_user = True
bpy.ops.wm.save_mainfile()
shutil.copy2(bpy.data.filepath, bpy.data.filepath.replace("bike_genies.blend", "bike_genies_bunnyhop_aprovado_2026-10-13.blend"))
print("aprovada e salva:", [a.name for a in bpy.data.actions if "bunny" in a.name])
