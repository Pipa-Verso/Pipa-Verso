import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for L, _ in LADOS:
    v = cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"); t = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")
    print(L, "pé (tornozelo→bola) aponta %.0f° do reto; ponta %.0f°" % (math.degrees(math.atan2(v.x, -v.y)), math.degrees(math.atan2(t.x, -t.y))))
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_pedalar_sentado_bmx"]; sc.frame_set(1)
for L, _ in LADOS:
    v = cab(f"{L}ToeBase") - cab(f"{L}Foot"); print(L, "no pedalar (q1): pé aponta %.0f° do reto" % math.degrees(math.atan2(v.x, -v.y)), "joelho x %.3f" % cab(f"{L}Leg").x)
for t in R.animation_data.nla_tracks: t.mute = False
