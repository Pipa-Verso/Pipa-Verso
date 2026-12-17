ACAO="guarda_andar_tras"; LADO="Left"; QS=(7,8,9); MAXP=33.0
# Limita a flexão plantar do pé no ar a MAXP (lei: 35°) nos quadros QS de ACAO/LADO: gira o pé só na dobradiça (canela×pé), curva suave.
import bpy, math
from mathutils import Quaternion, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; ad.action = bpy.data.actions[ACAO]; W = G.matrix_world
bl, bf, bt = (G.data.bones[LADO + n] for n in ("Leg", "Foot", "ToeBase"))
A0 = math.degrees((bf.head_local - bl.head_local).angle(bt.head_local - bf.head_local))
P = lambda b: W @ G.pose.bones[b].head
def plantar():
    s = P(LADO + "Foot") - P(LADO + "Leg"); f = P(LADO + "ToeBase") - P(LADO + "Foot"); return A0 - math.degrees(s.angle(f)), s.cross(f).normalized()
exc = {}
for f in QS:
    sc.frame_set(f); pl, n = plantar(); exc[f] = max(0.0, pl - MAXP)
fs = sorted(exc); v = [exc[f] for f in fs]
v = [max(v[max(0, i - 1):i + 2]) for i in range(len(v))]; v = [sum(v[max(0, i - 1):i + 2]) / len(v[max(0, i - 1):i + 2]) for i in range(len(v))]
pb = G.pose.bones[LADO + "Foot"]
for i, f in enumerate(fs):
    if v[i] < 0.05: continue
    sc.frame_set(f); pl, n = plantar(); Mw = W @ pb.matrix; h = Mw.translation.copy()
    pb.matrix = W.inverted() @ (Matrix.Translation(h) @ Quaternion(n, math.radians(v[i])).to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mw)
    bpy.context.view_layer.update(); pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
    sc.frame_set(f); print("q%d tornozelo %.1f -> %.1f" % (f, pl, plantar()[0]))
