import bpy
for n in ("Fios_RE_0516_0571", "Fios_RE_0581_0497"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o); print("removido", n)
bpy.ops.wm.save_mainfile()
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\exportar_unity.py", encoding="utf-8").read())
