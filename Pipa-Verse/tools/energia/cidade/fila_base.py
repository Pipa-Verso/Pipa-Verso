import bpy
ETAPAS = ["base"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\gerar_rede_blender.py", encoding="utf-8").read(), "gerar_rede_blender.py", "exec"))
for n in ("Ref_Grama",):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
