import bpy, shutil, os
bpy.app.driver_namespace["_pend"] = []
for n in ["andar_guarda_chuva","parado_guarda_chuva"]:
    a=bpy.data.actions.get(n)
    if a: a.name=n+"_APROVADA"; a.use_fake_user=True; print("ok", a.name)
    else: print("FALTA", n, [x.name for x in bpy.data.actions if n in x.name])
for ob in bpy.data.objects:
    if ob.animation_data and ob.animation_data.action and ob.animation_data.action.name.startswith(("andar_guarda","parado_guarda")):
        print("obj", ob.name, ob.animation_data.action.name)
bpy.ops.wm.save_mainfile()
f=bpy.data.filepath; novo=f.replace("TODAS_GTA4_2026-10-16.blend","TODAS_GTA4_APROVADO_2026-10-18b.blend"); shutil.copy2(f, novo); print("copiado", novo)
