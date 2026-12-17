import bpy, math
from mathutils import Vector as V, Euler
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for ac, q in (("on_rolar", 35), ("on_rolar", 45), ("on_rolar", 60), ("on_de_lado", 50)):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones
    omb = (P["braco.E"].head + P["braco.D"].head) / 2; qd = (P["coxa.E"].head + P["coxa.D"].head) / 2
    for nome, rot, alvo, d in (("lado", (85, 0, 90), V((0.05, 0.0, 0.25)), 2.0), ("omb", (75, 0, 60), omb, 0.8), ("quad", (75, 0, 120), qd, 0.8), ("baixo", (120, 0, 90), V((0, 0, 0.15)), 1.8), ("cima", (25, 0, -90), V((0, 0, 0.15)), 2.0)):
        r3.view_location = alvo; r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 600; sc.render.resolution_y = 400; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\rc_{ac[3:]}_{q}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
