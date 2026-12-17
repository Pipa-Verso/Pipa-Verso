# medidas para o Unity: guinada da linha por quadro e ponta do punho (referencial da pose: x direita, y cima, z frente)
import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions["empinar_lados_APROVADA"]
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
def loc(p): d = p - O; return f"({-d.dot(L):.3f},{d.dot(U):.3f},{d.dot(F):.3f})"
W = G.matrix_world
for fr in (0, 15, 30):
    sc.frame_set(fr)
    print(fr, "maoD", loc(W @ G.pose.bones["RightHand"].head), "cima", loc((W @ G.pose.bones["RightHandThumb3"].tail + W @ G.pose.bones["RightHandIndex1"].head) * 0.5), "baixo", loc(W @ G.pose.bones["RightHandPinky1"].head))
