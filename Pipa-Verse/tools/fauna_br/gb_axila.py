import bpy, math
from mathutils import Vector as V, Euler
g = bpy.data.objects["Gamba"]; arm = bpy.data.objects["Gamba_rig"]; sc = bpy.context.scene; ac = bpy.data.actions[globals().get("ACAO_X", "gb_cheirar")]
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.0005
def foto(nome):
    for lado, rot, x in (("E", (95, 0, 90), 0.05), ("D", (95, 0, -90), -0.05)):
        r3.view_location = V((x, -0.05, 0.07)); r3.view_distance = 0.16; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 800; sc.render.resolution_y = 580; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}_{lado}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update(); foto("ax_rep")
arm.animation_data.action = ac
for q in globals().get("QX", (13, 34, 54)): sc.frame_set(q); bpy.context.view_layer.update(); foto(f"ax_q{q}")
sp.overlay.show_overlays = True
