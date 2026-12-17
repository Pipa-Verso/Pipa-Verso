import bpy
for o in list(bpy.data.collections.get("_Teste").all_objects) if bpy.data.collections.get("_Teste") else []: bpy.data.objects.remove(o, do_unlink=True)
c = bpy.data.collections.get("_Teste")
if c: bpy.data.collections.remove(c)
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas\gerar_bicicletaria.py", encoding="utf-8").read())
