import bpy
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Rede Eletrica\Rede_Eletrica.blend")
ETAPAS = ["base"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\gerar_rede_blender.py", encoding="utf-8").read(), "gerar_rede_blender.py", "exec"))
ETAPAS = ["terreno"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\gerar_lt_se_blender.py", encoding="utf-8").read(), "gerar_lt_se_blender.py", "exec"))
bpy.ops.wm.save_mainfile()
