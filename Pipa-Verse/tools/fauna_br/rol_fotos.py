import bpy, math
from mathutils import Vector as V, Euler
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.hide_set(True); arm.animation_data.action = bpy.data.actions[globals().get("AC_F", "on_rolar")]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
for q in globals().get("QS_F", (0, 20, 35, 45, 60, 84)):
    sc.frame_set(q); bpy.context.view_layer.update()
    for nome, rot in (("fr", (82, 0, 10)), ("34", (70, 0, -130))):
        r3.view_location = V((0, 0, 0.25)); r3.view_distance = 2.6; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 520; sc.render.resolution_y = 360; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\rf_{nome}_{q}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
