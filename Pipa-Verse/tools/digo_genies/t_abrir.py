import bpy
f = r"D:/Pipa Verse/Pipa-Verse/Avatar/Digo_Genies_v14_conjuntos_bones_2026-10-30.blend"
bpy.app.timers.register(lambda: bpy.ops.wm.open_mainfile(filepath=f), first_interval=0.5)
print("abrindo")
