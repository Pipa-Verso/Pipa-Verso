import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import foto_lib; importlib.reload(foto_lib)
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
CUR = {"Thumb": (35, 30, 30), "Index": (55, 75, 40), "Middle": (60, 80, 45), "Ring": (65, 85, 45), "Pinky": (70, 85, 45)}
zera(); dobrar_dedos("Left", CUR); bpy.context.view_layer.update()
for ob in bpy.context.view_layer.objects: ob.hide_set(ob.name not in (R.name, M.name))
c = (mw @ PB["LeftHandMiddle2"].head)
for v, yaw, pit in (("dorso", 0, 70), ("frente", 90, 0), ("baixo", 20, -70), ("indic", 140, -10), ("mind", 40, 10), ("pol", 150, -45)):
    foto_lib.render(f"102_{v}", (c.x - 0.01, c.y, c.z - 0.01), 0.13, yaw, pit, res=(600, 600))
for t in R.animation_data.nla_tracks: t.mute = False
