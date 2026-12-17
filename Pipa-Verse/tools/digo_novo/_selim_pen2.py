import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import bmx_pecas as BP; importlib.reload(BP)
from mathutils.kdtree import KDTree
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions[globals().get("ACAO", "digo_pedalar_sentado_bmx")]
res = []
for f in globals().get("QS", (1, 10, 19, 28)):
    sc.frame_set(f); BP.colocar(2 * math.pi * (f - 1) / 36, 0.0); bpy.context.view_layer.update()
    s = BP.PECAS["Seat"]; W = s.matrix_world
    top = [W @ v.co for v in s.data.vertices if (W.to_3x3() @ v.normal).normalized().z > 0.5]
    kd = KDTree(len(top))
    for i, p in enumerate(top): kd.insert(Vector((p.x, p.y, 0)), i)
    kd.balance()
    co, _ = malha_atual(); pior = 9
    cand = co[(co[:, 2] < 0.70) & (co[:, 2] > 0.45)]
    for q in cand:
        p, i, d = kd.find(Vector((q[0], q[1], 0)))
        if d < 0.006 and q[2] > top[i].z - 0.05: pior = min(pior, q[2] - top[i].z)
    res.append((f, round(1000 * pior, 1)))
print("pele − superfície de cima do selim, só em cima da área do selim (mm, negativo = dentro):", res)
for t in R.animation_data.nla_tracks: t.mute = False
