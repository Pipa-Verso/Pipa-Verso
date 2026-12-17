# plano do volante do Fusca (F_Object_46) por PCA dos vértices: centro, normal (para o motorista), raio do aro
import bpy, numpy as np
from mathutils import Vector
o = bpy.data.objects["F_Object_46"]; M = o.matrix_world
P = np.array([tuple(M @ v.co) for v in o.data.vertices])
c = P.mean(axis=0); U, S, Vt = np.linalg.svd(P - c); n = Vector(Vt[2])
if n.y < 0: n = -n                                   # normal apontando para o motorista (+y = para trás)
d = np.linalg.norm((P - c) - np.outer((P - c) @ np.array(n), np.array(n)), axis=1)
print("centro", tuple(round(x, 3) for x in c), "normal", tuple(round(x, 3) for x in n), "inclinação da normal com a horizontal %.1f°" % np.degrees(np.arcsin(abs(n.z))))
print("raio: máx %.3f, percentis 90/95/99: %s" % (d.max(), [round(float(np.percentile(d, q)), 3) for q in (90, 95, 99)]))
import json; json.dump({"centro": list(map(float, c)), "normal": list(n), "raio_ext": float(np.percentile(d, 99))}, open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\volante_fusca.json", "w"))
G = bpy.data.objects["Genies"]; print("Genies em", tuple(round(x, 3) for x in G.matrix_world.translation), "escala", tuple(round(x, 3) for x in G.matrix_world.to_scale()))
pb = G.pose.bones; Wm = lambda b: G.matrix_world @ pb[b].matrix
for b in ("Hips", "Head", "LeftArm", "LeftHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase"):
    print(b, tuple(round(x, 3) for x in Wm(b).translation))
