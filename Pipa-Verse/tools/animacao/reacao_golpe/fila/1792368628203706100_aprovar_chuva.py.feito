import bpy, shutil
bpy.app.driver_namespace["_pend"] = []
a=bpy.data.actions["chuva"]; a.name="chuva_APROVADA"; a.use_fake_user=True; print("ok", a.name)
g=bpy.data.objects["Genies"]
if g.animation_data: g.animation_data.action=None
bpy.ops.wm.save_mainfile()
f=bpy.data.filepath; shutil.copy2(f, f.replace("TODAS_GTA4_2026-10-16.blend","TODAS_GTA4_APROVADO_2026-10-18.blend")); print("copiado")
