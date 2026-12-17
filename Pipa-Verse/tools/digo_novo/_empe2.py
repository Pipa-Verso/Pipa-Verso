import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
import bmx_pecas as BP; importlib.reload(BP)
from mathutils.kdtree import KDTree
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None; BP.colocar(0.0, 0.0); bpy.context.view_layer.update()
pts = []
for n in ("Frameset", "Seat", "Iron Bar"):
    o = BP.PECAS[n]; W = o.matrix_world; R3 = W.to_3x3()
    pts += [(W @ v.co, (R3 @ v.normal).normalized()) for v in o.data.vertices]
kd = KDTree(len(pts))
for i, (p, nn) in enumerate(pts): kd.insert(p, i)
kd.balance()
ergue = 0.047 + PEDAL_TOPO - 0.025 - 0.0025
for H, Y in ((0.84, 0.0), (0.86, 0.0), (0.88, -0.02), (0.90, -0.04)):
    pior = 0.0; tor = (0, 0); pen = 9
    for q in range(0, 36, 6):
        th = 2 * math.pi * q / 36; zera()
        girar("Hips", QX(30.0), Vector((0, Y, H)) - cab_rest("Hips"))
        for L, sx in LADOS:
            falta, tg, phi = pe_no_pedal(L, th, Vector((0.18 * sx, -1.0, 0.25)).normalized(), phi0=15.0, amp=10.0, ergue=ergue)
            pior = max(pior, falta); tor = (min(tor[0], tg), max(tor[1], tg))
        co, _ = malha_atual()
        for i in np.nonzero((np.abs(co[:, 0]) < 0.08) & (co[:, 2] < 0.8) & (co[:, 2] > 0.4))[0][::2]:
            p, j, d = kd.find(Vector(co[i]))
            if d < 0.03: pen = min(pen, (Vector(co[i]) - pts[j][0]).dot(pts[j][1]))
    print(f"em pé, quadril z {H:.2f} y {Y:.2f}: falta {1000 * pior:.0f} mm, tornozelo {tor[0]:.0f}..{tor[1]:.0f}°, corpo × quadro/selim {1000 * pen:.0f} mm (neg = dentro)")
zera()
for t in R.animation_data.nla_tracks: t.mute = False
