import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
R.animation_data.action = bpy.data.actions["digo_frustrado"]
MA = {L: L_._verts([f"{L}Hand"], 2) for L, _ in LADOS}; AN = {L: L_._verts([f"{L}ForeArm"], 2) for L, _ in LADOS}
CA = L_._verts(["Head"], 2); CO = L_._verts(["Head", "Neck", "Spine2"], 2)
for q in range(10, 76, 2):
    sc.frame_set(q + 1)
    s = []
    for L, _ in LADOS:
        a, _n = penetracao(MA[L], CA); b, _n = penetracao(AN[L], CO); s.append(f"{L[0]} mão {-100*a:5.1f} ante {-100*b:5.1f}")
    print(q, " | ".join(s))
