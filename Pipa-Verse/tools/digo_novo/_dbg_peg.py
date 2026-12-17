import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None; zera(); bpy.context.view_layer.update()
raio = 0.0106; folga = 0.0085
a0, u, npal, fdir = pegada_cilindro("Left")
a = a0 + npal * (raio + folga + 0.004) + fdir * 0.010
print("eixo", tuple(round(x, 3) for x in a), "u", tuple(round(x, 2) for x in u), "npal", tuple(round(x, 2) for x in npal), "fdir", tuple(round(x, 2) for x in fdir))
for dd in DEDOS:
    for k in (1, 2, 3):
        pb = PB[f"LeftHand{dd}{k}"]
        print(dd, k, "cabeça", tuple(round(x, 3) for x in pb.head), "dist ao eixo %.1f mm" % (1000 * L_._dist_reta(pb.head, a, u)), "ponta %.1f mm" % (1000 * L_._dist_reta(pb.tail, a, u)))
for t in R.animation_data.nla_tracks: t.mute = False
