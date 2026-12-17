import bpy, os
bpy.ops.wm.save_mainfile()
F = r"D:\Pipa Verse\Pipa-Verse\cenarios\Pistas\Pistas_Skate.blend"
if os.path.exists(F):
    bpy.ops.wm.open_mainfile(filepath=F)
else:
    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.ops.wm.save_as_mainfile(filepath=F)
print("aberto:", bpy.data.filepath)
