# Suaviza no tempo os ossos dos dedos (a animação original tem saltos de até 67°/quadro), mantendo início e fim.
import bpy, math
from mathutils import Quaternion
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
DED = [pb.name for pb in arm.pose.bones if any(k in pb.name for k in ("Finger", "Toe"))]
W = [math.exp(-(k / 2.0) ** 2) for k in range(-5, 6)]
for nome in globals().get("ACOES", ("jg_parado_a", "jg_espreguicar", "jg_parado_b")):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_end)
    Q = []
    for f in range(T + 1): sc.frame_set(f); Q.append({n: arm.pose.bones[n].rotation_quaternion.copy() for n in DED})
    for f in range(1, T):
        for n in DED:
            ref = Q[f][n]; acc = Quaternion((0, 0, 0, 0))
            for k, w in zip(range(-5, 6), W):
                q = Q[min(T, max(0, f + k))][n]
                if q.dot(ref) < 0: q = -q
                acc = Quaternion([a + w * b for a, b in zip(acc, q)])
            acc.normalize(); pb = arm.pose.bones[n]; pb.rotation_quaternion = acc; pb.keyframe_insert("rotation_quaternion", frame=f)
    print(nome, "dedos suavizados")
bpy.ops.wm.save_mainfile()
