import bpy
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Lojas\Lojas_Bike_Skate.blend")
print("arquivo novo:", bpy.data.filepath)
