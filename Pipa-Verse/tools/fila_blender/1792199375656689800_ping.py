import bpy
for n in ("Cube",):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Casas_Catalogo.blend")
print(bpy.app.version_string, bpy.data.filepath)
