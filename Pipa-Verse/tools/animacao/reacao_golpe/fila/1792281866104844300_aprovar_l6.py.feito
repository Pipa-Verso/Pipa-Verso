import bpy, shutil
bpy.app.driver_namespace["_pend"] = []
for n in ["andar_jeito_1","andar_jeito_2","andar_jeito_3","andar_jeito_4","andar_jeito_5","olhar_motor","lanche","fone","encostado","idle_raro_alongar","ajudar","porta_malas"]:
    a=bpy.data.actions.get(n)
    if a: a.name=n+"_APROVADA"; a.use_fake_user=True; print("ok", a.name)
    else: print("FALTA", n, [x.name for x in bpy.data.actions if n in x.name])
g=bpy.data.objects["Genies"]
if g.animation_data: g.animation_data.action=None
bpy.ops.wm.save_mainfile()
f=bpy.data.filepath; shutil.copy2(f, f.replace("TODAS_GTA4_2026-10-16.blend","TODAS_GTA4_lote6_APROVADO_2026-10-17.blend")); print("copiado")
