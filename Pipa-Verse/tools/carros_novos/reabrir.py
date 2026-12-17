import bpy
bpy.ops.wm.open_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_novos_importado_2026-10-16.blend")
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_novos.blend")
print(len(bpy.data.objects))
