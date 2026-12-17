import bpy
from mathutils import Vector as V
OBJ = globals().get("OBJ", "Quati"); ARMN = globals().get("ARMN", "Quati_rig")
g = bpy.data.objects[OBJ]; arm = bpy.data.objects[ARMN]; arm.animation_data_create(); ac = arm.animation_data.action; arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
arm.hide_set(False); arm.show_in_front = True; arm.data.display_type = 'STICK'
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); sp = area.spaces[0]
sp.shading.type = 'SOLID'; sp.shading.show_xray = True; sp.shading.xray_alpha = 0.35
OVERLAYS = True; SHADING = 'SOLID'
for v in ("lado", "tras"):
    COL = OBJ + "_jogo"; VISTA = v; NOME = f"ossos_{OBJ}_{v}"; OBJS = [OBJ]; FIXO = globals().get("FIXO_O", (V((-0.15, -0.34, 0.0)), V((0.15, 0.45, 0.36))))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
sp.shading.show_xray = False; arm.animation_data.action = ac
