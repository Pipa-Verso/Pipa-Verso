import bpy
from mathutils import Vector, Matrix
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions['xl_remar_APROVADA']; SK.animation_data.action = bpy.data.actions['xl_remar_APROVADA_skate']
sc.frame_set(0); bpy.context.view_layer.update()
M0 = Matrix(SK['SK_M0']); T = SK.matrix_world @ M0.inverted()
c = T @ Vector((-0.079, -0.023, 0.0)); nose = (T @ Vector((-0.079, -0.230, 0.011))) - (T @ Vector((-0.079, 0.214, 0.011)))
Gi = G.matrix_world.inverted()
print("Genies loc", tuple(round(x,3) for x in G.matrix_world.translation), "rot", tuple(round(x,3) for x in G.matrix_world.to_euler()))
print("centro do shape (chão) no espaço do Genies", tuple(round(x,3) for x in Gi @ c))
print("nose no espaço do Genies", tuple(round(x,3) for x in (Gi.to_3x3() @ nose).normalized()))
print("frente do Genies (−Y local?) peito:", tuple(round(x,3) for x in (G.pose.bones['Head'].head - G.pose.bones['Hips'].head)))
