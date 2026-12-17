import bpy, shutil
bpy.app.driver_namespace["_pend"] = []
for n in ["maos_ao_alto","abaixar","susto","sacudir_punho","desvio_lateral","andar_apressado","andar_com_medo"]:
    a=bpy.data.actions[n]; a.name=n+"_APROVADA"; a.use_fake_user=True; print("ok", a.name)
bpy.data.objects["Genies"].animation_data.action=None
c=bpy.data.objects["Celular_filmar"]; c.hide_viewport=True; c.hide_set(True)
bpy.ops.wm.save_mainfile()
f=bpy.data.filepath; shutil.copy2(f, f.replace("TODAS_GTA4_2026-10-16.blend","TODAS_GTA4_lote4_APROVADO_2026-10-17.blend")); print("copiado")
