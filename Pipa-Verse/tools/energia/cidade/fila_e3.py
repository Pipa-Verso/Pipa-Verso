import bpy
ETAPAS = ["torres", "subestacao"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\gerar_lt_se_blender.py", encoding="utf-8").read(), "gerar_lt_se_blender.py", "exec"))
bpy.ops.wm.save_mainfile()
