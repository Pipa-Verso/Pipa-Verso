import bpy, re
pk = bpy.data.objects["pipa_pegar"]; KP = bpy.data.objects["pipa_planar"]; G = bpy.data.objects["Genies"]; sc = bpy.context.scene
a = bpy.data.actions["seda_pegar_APROVADA"]
assert pk.animation_data.action == a and pk.data.shape_keys.animation_data.action == a
a.name = "pipa_pegar_APROVADA"; a.use_fake_user = True
print("slots:", [s.identifier for s in a.slots])
usadas = set()
for idb in list(bpy.data.objects) + [k for k in bpy.data.shape_keys]:
    ad = getattr(idb, "animation_data", None)
    if ad and ad.action: usadas.add(ad.action.name)
lixo = [x for x in bpy.data.actions if re.fullmatch(r"seda_pegar(\.\d+)?", x.name) and x.name not in usadas]
print("apagando:", [x.name for x in lixo])
for x in lixo: bpy.data.actions.remove(x)
G.animation_data.action = bpy.data.actions["pegar_pipa_APROVADA"]; sc.frame_set(30); m1 = pk.matrix_world.copy()
G.animation_data.action = bpy.data.actions["planar_APROVADA"]; KP.hide_set(False); sc.frame_set(15); m2 = KP.matrix_world.copy(); KP.hide_set(True)
print("pipa pegar q30 x planar q15:", round((m1.translation - m2.translation).length * 1000, 3), "mm")
G.animation_data.action = bpy.data.actions["pegar_pipa_APROVADA"]
bpy.ops.wm.save_mainfile()
print("final:", sorted(x.name for x in bpy.data.actions if any(k in x.name for k in ("pegar", "planar", "empinar_lados"))))
