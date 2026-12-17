import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B)
B.ESC = 1.0
from digo_bmx_base import *
E = 1.0 / 0.80                     # base está em 80%: reescala as medidas para 100%
CEN = B.CENTRO * E; EX = {k: v * E for k, v in B.EIXO0.items()}; PT = B.PEDAL_TOPO * E
def pedal100(l, th): return CEN + Matrix.Rotation(th, 3, 'X') @ (EX[l] - CEN)
B.pedal = pedal100
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
print("BMX 100 por cento: pedivela z", round(CEN.z, 3), "pedal de baixo z", round(pedal100("Left", 0).z, 3))
ergue = 0.047 + PT - 0.025 - 0.0025
for H in (0.80, 0.82, 0.84, 0.86):
  for Y in (0.12, 0.18):
    pior = 0.0; tor = (0, 0); jmax = 0
    for q in range(0, 36, 3):
        th = 2 * math.pi * q / 36; zera()
        girar("Hips", QX(28.0), Vector((0, Y, H)) - cab_rest("Hips"))
        for L, sx in LADOS:
            falta, tg, phi = B.pe_no_pedal(L, th, Vector((0.18 * sx, -1.0, 0.25)).normalized(), phi0=20.0, amp=15.0, ergue=ergue)
            pior = max(pior, falta); tor = (min(tor[0], tg), max(tor[1], tg))
            jmax = max(jmax, math.degrees((cab(f"{L}UpLeg") - cab(f"{L}Leg")).angle(cab(f"{L}Foot") - cab(f"{L}Leg"))))
    print(f"quadril z {H:.2f} y {Y:.2f}: falta {1000 * pior:.0f} mm, joelho até {jmax:.0f}°, tornozelo {tor[0]:.0f}..{tor[1]:.0f}°")
zera()
for t in R.animation_data.nla_tracks: t.mute = False
