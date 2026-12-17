# Pico de aceleração angular (graus/quadro²) por osso numa ação — régua de tremor. Uso: ACAO global.
import bpy, math
ACAO = globals().get("ACAO", "nadar_APROVADA")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[ACAO]
OSSOS = ["Hips", "Spine1", "Spine2", "Neck", "Head"] + [l + b for l in ("Left", "Right") for b in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")]
f0, f1 = map(int, bpy.data.actions[ACAO].frame_range); ROT = []
for fr in range(f0, f1 + 1):
    sc.frame_set(fr); ROT.append({b: (G.matrix_world @ G.pose.bones[b].matrix).to_quaternion() for b in OSSOS})
pico = []
for b in OSSOS:
    w = []
    for i in range(len(ROT) - 1):
        d = ROT[i + 1][b] @ ROT[i][b].inverted(); ax, an = d.to_axis_angle(); an = an if an <= math.pi else an - 2 * math.pi
        w.append(ax * math.degrees(an))
    ac = [((w[i + 1] - w[i]).length, i + 1) for i in range(len(w) - 1)]
    m = max(ac); pico.append((round(m[0], 1), m[1], b))
pico.sort(reverse=True); print(ACAO, pico[:8])
