import bpy
f = r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/fotos/tela_lado.png"
def tira():
    bpy.ops.screen.screenshot(filepath=f); return None
bpy.app.timers.register(tira, first_interval=3.0)
print('ok')
