import bpy, math
from mathutils import Vector as V, Euler
g = bpy.data.objects["Gamba"]; arm = bpy.data.objects["Gamba_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["gb_andar"]; sc.frame_set(7); bpy.context.view_layer.update()
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.0005
for nome, rot, alvo, d in (("gq7_34", (105, 0, 35), (0, 0.0, 0.04), 0.22), ("gq7_lado_baixo", (100, 0, 90), (0, -0.01, 0.04), 0.22), ("gq7_tras_baixo", (120, 0, 0), (0, 0.02, 0.04), 0.20)):
    r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 800; sc.render.resolution_y = 580; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
