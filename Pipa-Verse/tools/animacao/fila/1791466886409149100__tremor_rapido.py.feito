import bpy, math
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions["subir_escada_mao_APROVADA"]
OSSOS = ["Hips", "Spine1", "Spine2", "Neck", "Head", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot", "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand"]
rots = []
for f in range(37):
    sc.frame_set(f); bpy.context.view_layer.update()
    rots.append({b: (G.matrix_world @ G.pose.bones[b].matrix).to_quaternion() for b in OSSOS})
pior = []
for b in OSSOS:
    vel = [min(d, 360 - d) for d in (math.degrees(rots[i][b].rotation_difference(rots[(i + 1) % 36][b]).angle) for i in range(36))]   # ciclo: 18 == 0
    ac = [abs(vel[(i + 1) % 36] - vel[i]) for i in range(36)]
    pior.append((max(ac), b, max(vel)))
for a, b, v in sorted(pior, reverse=True)[:8]: print(f"{b}: acel max {a:.1f}°/q², vel max {v:.1f}°/q")
