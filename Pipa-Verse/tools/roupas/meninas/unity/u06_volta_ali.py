import bpy, os
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/Conjuntos_Ali.blend"
if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
    bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
