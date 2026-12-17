import bpy, math
from mathutils import Vector as V, Euler
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["on_andar"]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.001
for q in (7, 23):
    sc.frame_set(q); bpy.context.view_layer.update()
    for nome, rot in (("baixo", (150, 0, 20)), ("baixo2", (140, 0, -40))):
        r3.view_location = V((0, -0.31, 0.36)); r3.view_distance = 0.6; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 700; sc.render.resolution_y = 520; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\ax_on_{nome}_{q}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
