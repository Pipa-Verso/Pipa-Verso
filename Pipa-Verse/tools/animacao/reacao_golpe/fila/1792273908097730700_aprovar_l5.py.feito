import bpy, shutil
for n in ["filmar","olhar_ferido","fumar","carteiro"]:
    a=bpy.data.actions.get(n)
    if a: a.name=n+"_APROVADA"; a.use_fake_user=True; print("ok", a.name)
    else: print("FALTA", n, [x.name for x in bpy.data.actions if n in x.name])
bpy.ops.wm.save_mainfile()
f=bpy.data.filepath; shutil.copy2(f, f.replace("TODAS_GTA4_2026-10-16.blend","TODAS_GTA4_lote5_APROVADO_2026-10-17.blend")); print("copiado")
