import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
_pe0 = B._pe0; _pe0(); PE0 = B.PE0
for a in (26, 30, 34, 38):
    Q = Quaternion((0, 1, 0), math.radians(a))
    melhor = None
    for xf in (0.40, 0.48, 0.56, 0.64):
        for pl in (0, 10, 20, 30, 35):                                   # ponta do pé para baixo (graus): pé na ponta
            zera(); girar("Hips", QX(20.0), Q @ Vector((0, 0.10, 0.895)) - cab_rest("Hips"))
            qf = Quaternion(LV, math.radians(pl)); bola = Vector((xf, -0.02, 0.047))   # bola do pé no chão (osso 47 mm acima da sola)
            tornozelo = bola - qf @ PE0["Left"]
            falta = B.ik_polo("Left", tornozelo, Vector((0.3, -1, 0.2)).normalized()); girar("LeftFoot", qf); girar("LeftToeBase", Quaternion()); bpy.context.view_layer.update()
            tg = tornozelo_graus("Left")
            if falta <= 0.001 and -18 <= tg <= 35:
                k = math.degrees((cab("LeftUpLeg") - cab("LeftLeg")).angle(cab("LeftFoot") - cab("LeftLeg")))
                if melhor is None or pl < melhor[1]: melhor = (xf, pl, round(tg), round(k))
    print(f"bike inclinada {a}°:", "pé alcança: x %.2f, ponta %d°, tornozelo %d°, joelho %d°" % melhor if melhor else "não alcança o chão")
zera()
for t in R.animation_data.nla_tracks: t.mute = False
