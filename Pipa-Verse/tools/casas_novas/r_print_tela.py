import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            bpy.ops.wm.redraw_timer(type='DRAW_WIN_SWAP', iterations=3)
            with bpy.context.temp_override(window=w, area=a):
                bpy.ops.screen.screenshot_area(filepath=r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\fotos\tela.png")
