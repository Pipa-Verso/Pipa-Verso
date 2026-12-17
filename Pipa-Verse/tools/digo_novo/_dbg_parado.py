import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
SO_DEFINIR = True
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/digo_bmx_parado.py", encoding="utf-8").read())
pose(0); bpy.context.view_layer.update()
for L, sx in LADOS:
    om = cab(f"{L}Arm"); g = QB @ MANOPLA[L]
    print(L, "ombro", tuple(round(x, 3) for x in om), "manopla", tuple(round(x, 3) for x in g), "dist %.3f" % (om - g).length, "pulso", tuple(round(x, 3) for x in cab(f"{L}Hand")), "cotovelo", tuple(round(x, 3) for x in cab(f"{L}ForeArm")))
for t in R.animation_data.nla_tracks: t.mute = False
