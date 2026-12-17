import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["pedalar_bmx"]; sc.frame_set(0)
O = G.matrix_world.translation.copy(); O.z = 0; W = G.matrix_world; pb = G.pose.bones
def r(v): return tuple(round(c, 3) for c in (v - O))
for b in ("Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"): print(b, r(W @ pb[b].head))
for n in ("Pedal", "Pedal.001"):
    o = bpy.data.objects[n]; cs = [o.matrix_world @ Vector(c) for c in o.bound_box]; print(n, "centro", r(sum(cs, Vector()) / 8))
print("raiz BMX_Azul", r(bpy.data.objects["BMX_Azul"].matrix_world.translation), "Genies", tuple(round(c, 3) for c in G.matrix_world.translation))
