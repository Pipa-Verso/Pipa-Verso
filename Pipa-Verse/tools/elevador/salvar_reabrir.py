import bpy
P = r"D:/Pipa Verse/Pipa-Verse/cenarios/Mapa Relo City/Centro/Elevadores_Centro.blend"
bpy.ops.wm.save_as_mainfile(filepath=P)
def reabrir():
    bpy.ops.wm.open_mainfile(filepath=P)
    return None
bpy.app.timers.register(reabrir, first_interval=0.5)
print("salvo", P)
