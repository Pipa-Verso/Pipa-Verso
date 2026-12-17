import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import foto_lib; importlib.reload(foto_lib)
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None; zera()
CURVA = {"Thumb": (35, 30, 30), "Index": (60, 85, 60), "Middle": (65, 90, 60), "Ring": (68, 90, 60), "Pinky": (70, 90, 60)}
dobrar_dedos("Left", CURVA); bpy.context.view_layer.update()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
for dd in ("Index", "Middle"):
    p = mw @ PB[f"LeftHand{dd}3"].tail
    for v, yaw, pit in (("a", 0, 10), ("b", 60, 40), ("c", -60, -20)):
        foto_lib.render(f"96_{dd}_{v}", (p.x, p.y, p.z), 0.09, yaw, pit, res=(500, 500))
