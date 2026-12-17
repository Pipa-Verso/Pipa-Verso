import bpy
a = bpy.data.actions.get("segurar_foto")
velho = bpy.data.actions.get("segurar_foto_APROVADA")
if velho: bpy.data.actions.remove(velho)
c = a.copy(); c.name = "segurar_foto_APROVADA"; c.use_fake_user = True
f = bpy.data.objects["foto_ref"]
if f.animation_data and f.animation_data.action:
    fa = f.animation_data.action.copy(); fa.name = "segurar_foto_APROVADA_foto"; fa.use_fake_user = True
bpy.ops.wm.save_mainfile()
bpy.ops.wm.save_as_mainfile(filepath="D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/prologo_foto_genies_APROVADO_2026-10-16.blend", copy=True)
print("aprovada salva")
