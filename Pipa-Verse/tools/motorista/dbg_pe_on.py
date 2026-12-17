import bpy, json
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0; sc = bpy.context.scene
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = bpy.data.actions["dirigir_onibus"]; sc.frame_set(10)
P = lambda b: G.matrix_world @ G.pose.bones[b].head - O
for b in ("Hips", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase", "LeftLeg", "LeftFoot", "LeftToeBase"): print(b, tuple(round(x, 3) for x in P(b)))
o = bpy.data.objects["Onibus_Pedal_Acel"]; cs = [o.matrix_world @ v.co - O for v in o.data.vertices]
print("acel min", tuple(round(min(c[k] for c in cs), 3) for k in range(3)), "max", tuple(round(max(c[k] for c in cs), 3) for k in range(3)))
print("acel matriz", [tuple(round(x, 3) for x in r) for r in o.matrix_world.to_3x3()])
G.animation_data.action = None
for t in G.animation_data.nla_tracks: t.mute = False
