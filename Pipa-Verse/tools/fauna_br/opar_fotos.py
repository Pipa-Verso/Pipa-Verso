import bpy, math
from mathutils import Vector as V, Euler
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["on_parado"]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for q in (10, 52, 92, 126):
    sc.frame_set(q); bpy.context.view_layer.update()
    for nome, rot, alvo, d in (("lado", (88, 0, -90), (0, -0.30, 0.45), 1.9), ("34", (78, 0, -35), (0, -0.55, 0.55), 1.0), ("pesc", (80, 0, 45), (0, -0.48, 0.58), 0.75), ("garg", (105, 0, -20), (0, -0.50, 0.50), 0.7)):
        r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 700; sc.render.resolution_y = 500; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\opar_{nome}_{q}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
