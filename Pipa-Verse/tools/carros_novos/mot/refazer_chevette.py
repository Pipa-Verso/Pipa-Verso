import bpy
col = bpy.data.collections.get("Mot_Chevette")
if col:
    for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col)
for m in [m for m in bpy.data.meshes if m.users == 0]: bpy.data.meshes.remove(m)
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
REF = "Chevette"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\montar_carro.py", encoding="utf-8").read())
