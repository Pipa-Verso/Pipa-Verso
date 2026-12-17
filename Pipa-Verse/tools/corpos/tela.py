import bpy
w = bpy.context.window_manager.windows[0]
with bpy.context.temp_override(window=w):
    bpy.ops.screen.screenshot(filepath=r"D:/Pipa Verse/Pipa-Verse/tools/corpos/fotos/tela.png")
