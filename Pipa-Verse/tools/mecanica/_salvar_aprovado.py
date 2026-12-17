import bpy
bpy.ops.wm.save_mainfile()
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Lojas\Fachada_Mecanica_APROVADO_2026-10-19.blend", copy=True)
print("salvo", bpy.data.filepath)
