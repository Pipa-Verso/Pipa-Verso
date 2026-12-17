import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
for desce, av in ((0.038, 0.012), (0.038, 0.020)):
    cur = curvas_contorno("Left", 0.0216, desce, av)
    print(f"desce {1000*desce:.0f} avança {1000*av:.0f}:", {k: tuple(round(x) for x in v) for k, v in cur.items()})
