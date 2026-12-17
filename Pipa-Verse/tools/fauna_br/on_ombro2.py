import bpy, math
from mathutils import Vector as V, Euler
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; ac = bpy.data.actions[globals().get("ACAO_X", "on_andar")]
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.0005
def foto(nome):
    for lado, rot, x in (("E", (85, 0, 140), 0.12), ("D", (85, 0, -140), -0.10)):
        r3.view_location = V((x, -0.40, 0.42)); r3.view_distance = 0.40; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 800; sc.render.resolution_y = 580; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}_{lado}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update(); foto("oaf_rep")
arm.animation_data.action = ac
for q in globals().get("QX", (13, 34, 54)): sc.frame_set(q); bpy.context.view_layer.update(); foto(f"oaf_q{q}")
sp.overlay.show_overlays = True
