import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene; cel = bpy.data.objects['Celular']
sc.frame_set(0); bpy.context.view_layer.update()
R = cel.matrix_world.to_3x3().normalized()
print("X", tuple(round(x, 2) for x in R.col[0]), "Y", tuple(round(x, 2) for x in R.col[1]), "Z", tuple(round(x, 2) for x in R.col[2]))
o4 = bpy.data.objects['Object_4']; o5 = bpy.data.objects['Object_5']
c4 = sum((o4.matrix_world @ Vector(c) for c in o4.bound_box), Vector()) / 8; c5 = sum((o5.matrix_world @ Vector(c) for c in o5.bound_box), Vector()) / 8
print("tela - corpo (mundo):", tuple(round(x, 4) for x in (c5 - c4)), "pais:", o4.parent.name if o4.parent else None, o5.parent.name if o5.parent else None)
dims = [(o.name, tuple(round(x, 3) for x in o.dimensions)) for o in (o4, o5)]
print(dims, "escala Celular", tuple(round(x, 4) for x in cel.scale))
import json
from mathutils import Quaternion, Matrix
j = json.load(open(r'D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/celular_encaixe.json'))
M = Matrix.Translation(j['pos']) @ Quaternion(j['rot_wxyz']).to_matrix().to_4x4()
E = arm.matrix_world @ P['RightHand'].matrix @ M
print("Z esperado", tuple(round(x, 2) for x in E.to_3x3().normalized().col[2]), "pos esperada", tuple(round(x, 3) for x in E.translation), "pos real", tuple(round(x, 3) for x in cel.matrix_world.translation))
print("rotation_mode", cel.rotation_mode, "quat", tuple(round(x, 3) for x in cel.rotation_quaternion), "euler", tuple(round(x, 2) for x in cel.rotation_euler), "delta", tuple(cel.delta_rotation_quaternion), "constraints", [c.type for c in cel.constraints])
ad = cel.animation_data; print("ação", ad.action.name if ad and ad.action else None)
