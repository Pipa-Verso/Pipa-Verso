import bpy
from mathutils import Vector as V
g = bpy.data.objects["Quati"]; arm = bpy.data.objects["Quati_rig"]; ac = arm.animation_data.action; arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
bpy.context.view_layer.update(); OVERLAYS = False; SHADING = 'MATERIAL'
COL = "Quati_jogo"; VISTA = "frente"; NOME = "zq_Quati_repouso_frente"; OBJS = ["Quati"]; FIXO = (V((-0.10, 0.0, 0.0)), V((0.10, 0.26, 0.26)))
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
arm.animation_data.action = ac
