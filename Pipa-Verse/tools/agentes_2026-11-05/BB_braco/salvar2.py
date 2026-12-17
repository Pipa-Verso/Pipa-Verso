import bpy
G = bpy.data.objects["Genies"]; sc = bpy.context.scene; f = bpy.data.objects["foto_ref"]
for n in ("segurar_foto_cima", "pegar_foto_chao"):
    bpy.data.actions[n].use_fake_user = True
    fa = bpy.data.actions.get(n + "_foto")
    if fa: fa.use_fake_user = True
a = bpy.data.actions["segurar_foto_cima"]; G.animation_data.action = a; G.animation_data.action_slot = a.slots[0]
fa = bpy.data.actions["segurar_foto_cima_foto"]; f.animation_data.action = fa; f.animation_data.action_slot = fa.slots[0]
sc.frame_start, sc.frame_end = 0, 59; sc.frame_set(0)
for ar in bpy.context.screen.areas:
    if ar.type == 'VIEW_3D': ar.spaces[0].overlay.show_overlays = True
bpy.ops.wm.save_mainfile()
bpy.ops.wm.save_as_mainfile(filepath="D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/APROVAR_segurar_foto_cima_2026-11-05.blend", copy=True)
print("salvo")
