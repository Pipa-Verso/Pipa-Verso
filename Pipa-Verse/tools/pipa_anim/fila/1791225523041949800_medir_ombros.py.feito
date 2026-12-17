import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions["recolher_pipa_APROVADA"]
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
for fr in (0, 9):
    sc.frame_set(fr); s = f"q{fr}"
    for n in ("Hips", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "RightShoulder", "RightArm", "RightHand"):
        d = G.matrix_world @ G.pose.bones[n].head - O
        s += f" {n}({-d.dot(L):.3f},{d.dot(U):.3f},{d.dot(F):.3f})"
    print(s)
