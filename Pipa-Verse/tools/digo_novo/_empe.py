import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
import bmx_pecas as BP; importlib.reload(BP)
from mathutils.kdtree import KDTree
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None; BP.colocar(0.0, 0.0); bpy.context.view_layer.update()
fr = BP.PECAS["Frameset"]; W = fr.matrix_world; tubo = [W @ v.co for v in fr.data.vertices]
kd = KDTree(len(tubo))
for i, p in enumerate(tubo): kd.insert(p, i)
kd.balance()
g = L_._grupos(); dom = g["dom"]
ergue = 0.047 + PEDAL_TOPO - 0.025 - 0.0025
for H, Y in ((0.82, 0.04), (0.84, 0.04), (0.84, 0.0), (0.86, 0.0)):
    pior = 0.0; tor = (0, 0); folga = 9
    for q in range(0, 36, 4):
        th = 2 * math.pi * q / 36; zera()
        girar("Hips", QX(30.0), Vector((0, Y, H)) - cab_rest("Hips"))
        for L, sx in LADOS:
            falta, tg, phi = pe_no_pedal(L, th, Vector((0.18 * sx, -1.0, 0.25)).normalized(), phi0=15.0, amp=10.0, ergue=ergue)
            pior = max(pior, falta); tor = (min(tor[0], tg), max(tor[1], tg))
        co, _ = malha_atual()
        for i in np.nonzero((np.abs(co[:, 0]) < 0.05) & (co[:, 2] < 0.75))[0][::2]:
            p, j, d = kd.find(Vector(co[i]))
            folga = min(folga, d)
    print(f"em pé, quadril z {H:.2f} y {Y:.2f}: falta {1000 * pior:.0f} mm, tornozelo {tor[0]:.0f}..{tor[1]:.0f}°, gancho/coxas × quadro {1000 * folga:.0f} mm")
zera()
for t in R.animation_data.nla_tracks: t.mute = False
