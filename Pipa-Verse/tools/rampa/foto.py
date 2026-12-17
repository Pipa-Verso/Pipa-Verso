import bpy
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW')
sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = 1200, 800
sc.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\rampa\rampa.png"
with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
