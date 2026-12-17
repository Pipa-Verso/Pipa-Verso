import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_pedalar_sentado_bmx"]
g = L_._grupos(); dom = g["dom"]; L = "Left"
pes = np.nonzero(np.isin(dom, [f"{L}Foot", f"{L}ToeBase"]))[0]
for f in range(1, 37, 3):
    bpy.context.scene.frame_set(f); co, _ = malha_atual(); th = 2 * math.pi * (f - 1) / 36; pc = np.array(pedal(L, th)); pp = co[pes]
    sob = (np.abs(pp[:, 0] - pc[0]) < 0.047) & (np.abs(pp[:, 1] - pc[1]) < 0.039)
    gap = float(pp[sob, 2].min()) - (pc[2] + 0.0115) if sob.any() else None
    print(f, "pedal z %.3f" % pc[2], "sola−pedal %s mm" % (round(1000 * gap, 1) if gap is not None else "-"), "tornozelo %.0f°" % tornozelo_graus(L), "toe z %.3f" % cab(f"{L}ToeBase").z)
for t in R.animation_data.nla_tracks: t.mute = False
