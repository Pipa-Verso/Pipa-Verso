import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
R.animation_data.action = bpy.data.actions["digo_frustrado"]
TR = L_._verts(["Hips", "Spine", "Spine1", "Spine2", "Neck"], 2)
for q in list(range(12, 26, 2)) + list(range(60, 76, 2)):
    sc.frame_set(q + 1); s = []
    for L, _ in LADOS:
        a, _n = penetracao(L_._verts([f"{L}Hand", f"{L}ForeArm"], 3), TR); s.append(f"{L[0]} {-100*a:5.1f}")
    print(q, " ".join(s), "pulso", [tuple(round(c, 2) for c in cab(f"{L}Hand")) for L, _ in LADOS])
