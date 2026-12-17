import bpy
ETAPAS = ["postes", "fios", "ramais", "conferir"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\gerar_rede_blender.py", encoding="utf-8").read(), "gerar_rede_blender.py", "exec"))
bpy.ops.wm.save_mainfile()
