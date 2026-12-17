import bpy, math
arm = bpy.data.objects["Gato_rig"]
for pb in arm.pose.bones: pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
R = math.radians; P = arm.pose.bones
P["cabeca"].rotation_euler = (0, 0, R(25)); P["pescoco"].rotation_euler = (R(-10), 0, 0)
P["braco.E"].rotation_euler = (R(-50), 0, 0); P["antebraco.E"].rotation_euler = (R(70), 0, 0); P["mao.E"].rotation_euler = (R(40), 0, 0)
P["coxa.D"].rotation_euler = (R(30), 0, 0); P["perna.D"].rotation_euler = (R(-40), 0, 0)
P["lombar"].rotation_euler = (R(12), 0, 0)
for i in range(1, 7): P[f"rabo{i}"].rotation_euler = (R(-12), 0, R(8))
bpy.context.view_layer.update()
from mathutils import Vector
OVERLAYS = False; SHADING = 'MATERIAL'
for v, nm in (("lado", "dobra_lado"), ("rosto34", "dobra_rosto34"), ("tres4", "dobra_tres4")):
    COL="Gato"; VISTA=v; NOME=nm; OBJS=["Gato"]; FIXO=(Vector((-0.12, -0.33, 0.0)), Vector((0.12, 0.42, 0.38)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0)
