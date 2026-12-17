import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils.kdtree import KDTree
R.animation_data.action = bpy.data.actions["digo_frustrado"]
g = L_._grupos(); dom = g["dom"]
for q in (16, 18, 20, 68, 70):
    sc.frame_set(q + 1); co, no = malha_atual()
    kd = KDTree(len(g["tronco"]))
    for i, t in enumerate(g["tronco"]): kd.insert(co[t], i)
    kd.balance(); pior = (-9, None, None, 0)
    for i in g["amostra"]:
        _, j, d = kd.find(co[i]); t = g["tronco"][j]
        if d > 0.06: continue
        p = -float(np.dot(co[i] - co[t], no[t]))
        if p > pior[0]: pior = (p, dom[i], dom[t], d)
    print(q, f"prof {100*pior[0]:.1f} cm", pior[1], "->", pior[2], f"dist {100*pior[3]:.1f} cm")
