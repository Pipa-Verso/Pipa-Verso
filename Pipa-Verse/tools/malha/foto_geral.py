import bpy
s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = 1920, 1080
s.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\malha\qa\geral.png"
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(write_still=True, view_context=True)
