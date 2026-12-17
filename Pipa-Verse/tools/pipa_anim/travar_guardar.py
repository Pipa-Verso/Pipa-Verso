import bpy, shutil
G = bpy.data.objects["Genies"]; pg = bpy.data.objects["pipa_guardar"]
a_corpo = bpy.data.actions["guardar_pipa"]; a_pipa = pg.animation_data.action
a_seda = pg.data.shape_keys.animation_data.action
print("pelo objeto:", a_corpo.name, a_pipa.name, a_seda.name, "| mesma:", a_pipa == a_seda)
for a, novo in ((a_corpo, "guardar_pipa_APROVADA"), (a_pipa, "pipa_guardar_APROVADA")):
    old = bpy.data.actions.get(novo)
    if old and old != a: bpy.data.actions.remove(old)
    a.name = novo; a.use_fake_user = True; assert a.name == novo
if a_seda != a_pipa:
    a_seda.name = "seda_guardar_APROVADA"; a_seda.use_fake_user = True
pg.data.name = "pipa_guardar_APROVADA"; pg.data.use_fake_user = True
G.animation_data.action = a_corpo
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_guardar_aprovada_2026-10-05.blend"))
print("ok", sorted(x.name for x in bpy.data.actions if "APROVADA" in x.name and any(k in x.name for k in ("pegar", "guardar", "planar", "empinar_lados"))))
