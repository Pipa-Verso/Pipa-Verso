import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
cur, v, folga, ds = curvas_pegada_malha("Left", 0.0216, {"Thumb": (20, 25, 25), "Index": (45, 60, 35), "Middle": (50, 65, 40), "Ring": (55, 70, 40), "Pinky": (60, 72, 40)})
print({k: tuple(round(x) for x in vv) for k, vv in cur.items()}, "folga %.1f mm desce %.1f mm" % (1000 * folga, 1000 * ds))
