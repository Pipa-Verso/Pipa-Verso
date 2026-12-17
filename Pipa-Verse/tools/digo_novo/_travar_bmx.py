import bpy
for n in ("digo_pedalar_sentado_bmx", "digo_parado_bmx", "digo_montar_bmx", "digo_parado"):
    a = bpy.data.actions.get(n)
    if a: a.name = n + "_APROVADA"; a.use_fake_user = True
bpy.ops.wm.save_mainfile()
bpy.ops.wm.save_as_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/digo_novo_TODAS_APROVADAS_2026-10-11.blend", copy=True)
print(sorted(a.name for a in bpy.data.actions if a.name.endswith("_APROVADA")))
