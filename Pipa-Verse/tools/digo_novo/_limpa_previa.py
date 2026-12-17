import bpy
R = bpy.data.objects["Digo_novo_rig"]
for t in list(R.animation_data.nla_tracks): R.animation_data.nla_tracks.remove(t)
for h in list(bpy.app.handlers.frame_change_post):
    if getattr(h, "__name__", "") == "_ref_carretel_h": bpy.app.handlers.frame_change_post.remove(h)
for n in ("ref_carretel", "ref_linha"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
for a in ("digo_pipa_parado", "digo_puxar_linha"):
    if a in bpy.data.actions: bpy.data.actions[a].name = a + "_v1_REPROVADA"
print("limpo")
