import bpy, math
from mathutils import Vector as V, Euler
sc = bpy.context.scene
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.001
for nome, rot, alvo, d in globals().get("FOTOS", [("on_lado", (90, 0, 90), (0, 0, 0.4), 2.6), ("on_rosto34", (82, 0, -30), (0, -0.62, 0.62), 0.9), ("on_baixo", (120, 0, 60), (0, 0, 0.3), 2.2), ("on_tras", (95, 0, 0), (0, 0.3, 0.4), 1.8)]):
    r3.view_perspective = 'PERSP'; r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 800; sc.render.resolution_y = 580; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
