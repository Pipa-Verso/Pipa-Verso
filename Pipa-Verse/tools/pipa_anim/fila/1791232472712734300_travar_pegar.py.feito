import bpy, shutil
G = bpy.data.objects["Genies"]; pk = bpy.data.objects["pipa_pegar"]
a_corpo = bpy.data.actions["pegar_pipa"]
a_pipa = pk.animation_data.action
a_seda = pk.data.shape_keys.animation_data.action
print("pelo objeto:", a_corpo.name, a_pipa.name, a_seda.name)
for a, novo in ((a_corpo, "pegar_pipa_APROVADA"), (a_pipa, "pipa_pegar_APROVADA"), (a_seda, "seda_pegar_APROVADA")):
    old = bpy.data.actions.get(novo)
    if old and old != a: bpy.data.actions.remove(old)
    a.name = novo; a.use_fake_user = True
    assert a.name == novo, a.name
pk.data.name = "pipa_pegar_APROVADA"; pk.data.use_fake_user = True
G.animation_data.action = a_corpo
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_pegar_aprovada_2026-10-05.blend"))
print("travado:", [a.name for a in bpy.data.actions if "pegar" in a.name or "planar" in a.name or "empinar_lados" in a.name])
