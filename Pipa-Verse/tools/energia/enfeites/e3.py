import bpy
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
ETAPAS = ["ref", "tenis", "rabiolas"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites\gerar_enfeites.py", encoding="utf-8").read(), "gerar_enfeites.py", "exec"))
bpy.ops.wm.save_mainfile()
