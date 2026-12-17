# Conferência do montar/descer: corpo × bike (pele dentro das peças) e torção da cintura, quadro a quadro.
import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import bmx_pecas as BP; importlib.reload(BP)
from mathutils.kdtree import KDTree
def ss(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
def alfa(f):
    ks = [(0, 12.0), (12, 46.0), (30, 46.0), (40, 0.0)]
    if f <= 0: return ks[0][1]
    for (fa, a), (fb, b) in zip(ks, ks[1:]):
        if f <= fb: return a + (b - a) * ss((f - fa) / (fb - fa))
    return ks[-1][1]
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_montar_bmx"]
g = L_._grupos(); dom = g["dom"]
corpo = np.nonzero(~np.array([d.startswith(("LeftHand", "RightHand")) for d in dom]))[0][::2]
res = []
for f in range(0, 46, 2):
    sc.frame_set(f + 1); BP.colocar(math.pi / 2, alfa(f)); bpy.context.view_layer.update()
    pts = []
    for n in ("Frameset", "Seat", "Iron Bar", "Back Wheel", "Front Wheel", "Forks", "Bars", "Stem", "Chain", "Crankset.001", "Crankset.008", "Pedal", "Pedal.001", "Peg", "Peg.001", "Peg.002", "Peg.003"):
        o = BP.PECAS.get(n)
        if not o: continue
        W = o.matrix_world; R3 = W.to_3x3()
        pts += [(W @ v.co, (R3 @ v.normal).normalized(), n) for v in o.data.vertices]
    kd = KDTree(len(pts))
    for i, (p, nn, n) in enumerate(pts): kd.insert(p, i)
    kd.balance(); co, _ = malha_atual(); pior = (9, "")
    for i in corpo:
        p, j, d = kd.find(Vector(co[i]))
        if d < 0.03:
            pen = (Vector(co[i]) - pts[j][0]).dot(pts[j][1])
            if pen < pior[0]: pior = (pen, pts[j][2])
    tw = giro_entre("Hips", "Spine") + giro_entre("Spine", "Spine1") + giro_entre("Spine1", "Spine2")
    res.append(f"{f}: corpo×bike {1000 * pior[0]:.0f} mm ({pior[1]}), torção tronco {tw:.0f}°, tornozelos E {tornozelo_graus('Left'):.0f} D {tornozelo_graus('Right'):.0f}")
print("\n".join(res))
for t in R.animation_data.nla_tracks: t.mute = False
