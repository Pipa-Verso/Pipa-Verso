import bpy, math
from mathutils import Vector as V, Euler
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["on_andar"]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for q in range(0, 31, 4):
    sc.frame_set(q); bpy.context.view_layer.update()
    r3.view_perspective = 'PERSP'; r3.view_location = V((0, 0.0, 0.42)); r3.view_distance = 3.3; r3.view_rotation = Euler([math.radians(a) for a in (88, 0, -90)]).to_quaternion()
    sc.render.resolution_x = 900; sc.render.resolution_y = 500; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\ols_{q:02d}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
