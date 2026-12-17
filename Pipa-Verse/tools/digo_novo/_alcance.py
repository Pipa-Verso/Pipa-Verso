import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
braco = (cab_rest("LeftForeArm") - cab_rest("LeftArm")).length + (cab_rest("LeftHand") - cab_rest("LeftForeArm")).length
print("braço (ombro→pulso) %.3f m; manopla E" % braco, tuple(round(x, 3) for x in MANOPLA["Left"]))
for inc in ((30, 50, 62), (35, 58, 70), (40, 65, 78), (35, 60, 75), (30, 55, 80)):
    zera(); girar("Hips", QX(inc[0]), Vector((0, 0.08, 0.74)) - cab_rest("Hips")); girar("Spine", QX((inc[0] + inc[1]) / 2)); girar("Spine1", QX(inc[1])); girar("Spine2", QX(inc[2]))
    bpy.context.view_layer.update(); om = cab("LeftArm")
    print(inc, "ombro", tuple(round(x, 3) for x in om), "dist. ao centro da pegada ~ %.3f" % (om - MANOPLA["Left"]).length)
zera()
for t in R.animation_data.nla_tracks: t.mute = False
