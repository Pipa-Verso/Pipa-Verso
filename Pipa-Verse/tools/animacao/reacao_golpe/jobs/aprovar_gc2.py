import bpy, shutil
for a in bpy.data.actions:
    if a.name.startswith(("andar_guarda_chuva_guarda","parado_guarda_chuva_guarda")):
        a.name=a.name.replace("_guarda_chuva_guarda","_guarda_chuva_guarda_APROVADA") if "APROVADA" not in a.name else a.name; a.use_fake_user=True; print("ok", a.name)
bpy.ops.wm.save_mainfile()
f=bpy.data.filepath; shutil.copy2(f, f.replace("TODAS_GTA4_2026-10-16.blend","TODAS_GTA4_APROVADO_2026-10-18b.blend")); print("copiado")
