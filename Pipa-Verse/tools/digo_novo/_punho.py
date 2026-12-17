import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import foto_lib; importlib.reload(foto_lib)
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None; zera()
CURVA = globals().get("CURVA", {"Thumb": (35, 30, 30), "Index": (60, 85, 60), "Middle": (65, 90, 60), "Ring": (68, 90, 60), "Pinky": (70, 90, 60)})
for L, _ in LADOS: dobrar_dedos(L, CURVA)
bpy.context.view_layer.update()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
P = globals().get("PREF", "95")
h = cab("LeftHand")
for v, yaw, pit in (("cima", 0, 89), ("frente", 0, 0), ("baixo", 0, -89), ("ponta", 90, 0), ("diag", -35, -30), ("tras", 180, 10)):
    foto_lib.render(f"{P}_{v}", (h.x + 0.09, h.y - 0.01, h.z - 0.01), 0.20, yaw, pit, res=(700, 700))
