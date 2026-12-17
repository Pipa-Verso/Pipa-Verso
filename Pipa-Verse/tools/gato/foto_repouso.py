import bpy
from mathutils import Vector
arm = bpy.data.objects["Gato_rig"]; ac = arm.animation_data.action; arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update()
OVERLAYS = False; SHADING = 'MATERIAL'
COL="Gato"; VISTA="lado"; NOME="repouso_lado"; OBJS=["Gato"]; FIXO=(Vector((-0.1, -0.33, 0.0)), Vector((0.1, 0.42, 0.38)))
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
arm.animation_data.action = ac
