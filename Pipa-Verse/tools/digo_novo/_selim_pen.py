import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import bmx_pecas as BP; importlib.reload(BP)
from mathutils.kdtree import KDTree
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_pedalar_sentado_bmx"]
for f in (1, 10, 19, 28):
    sc.frame_set(f); BP.colocar(2 * math.pi * (f - 1) / 36, 0.0); bpy.context.view_layer.update()
    s = BP.PECAS["Seat"]; me = s.data; W = s.matrix_world
    top = [(W @ v.co, (W.to_3x3() @ v.normal).normalized()) for v in me.vertices if (W.to_3x3() @ v.normal).normalized().z > 0.6]
    co, _ = malha_atual(); kd = KDTree(len(co))
    for i, p in enumerate(co): kd.insert(p, i)
    kd.balance(); pior = 9
    for p, n in top:
        for (q, i, d) in kd.find_range(p, 0.06):
            pen = (Vector(q) - p).dot(n)                                      # negativo = pele abaixo da superfície do selim
            if abs((Vector(q) - p) - n * (Vector(q) - p).dot(n)) if False else True: pass
            pior = min(pior, pen)
    print("quadro", f, "pele mais abaixo da superfície de cima do selim: %.1f mm" % (1000 * pior))
for t in R.animation_data.nla_tracks: t.mute = False
