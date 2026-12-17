import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
for H, Y in ((0.79, 0.15), (0.80, 0.15), (0.80, 0.18), (0.81, 0.18), (0.82, 0.18), (0.82, 0.21)):
    pior = 0.0; tor = (0, 0); jmax = 0
    for q in range(0, 36, 2):
        th = 2 * math.pi * q / 36; zera()
        girar("Hips", QX(26.0), Vector((0, Y, H)) - cab_rest("Hips"))
        for L, sx in LADOS:
            falta, tg, phi = pe_no_pedal(L, th, Vector((0.45 * sx, -1.0, 0.25)).normalized(), ergue=0.034)
            pior = max(pior, falta); tor = (min(tor[0], tg), max(tor[1], tg))
            jmax = max(jmax, math.degrees((cab(f"{L}UpLeg") - cab(f"{L}Leg")).angle(cab(f"{L}Foot") - cab(f"{L}Leg"))))
    print(f"quadril z {H:.2f} y {Y:.2f}: falta {1000 * pior:.0f} mm, joelho até {jmax:.0f}°, tornozelo {tor[0]:.0f}..{tor[1]:.0f}°")
zera()
for t in R.animation_data.nla_tracks: t.mute = False
