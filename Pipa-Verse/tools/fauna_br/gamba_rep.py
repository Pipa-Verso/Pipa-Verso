import bpy, math
from mathutils import Vector as V, Euler
arm = bpy.data.objects["Gamba_rig"]; sc = bpy.context.scene; ac = arm.animation_data.action; arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update()
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for nome, rot in (("gb_rep_tras", (100, 0, 0)), ("gb_rep_baixo", (160, 0, 30))):
    r3.view_location = V((0, 0.08, 0.06)); r3.view_distance = 0.15; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 800; sc.render.resolution_y = 580; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
arm.animation_data.action = ac; sp.overlay.show_overlays = True
