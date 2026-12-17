import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
import bmx_pecas as BP; importlib.reload(BP); BP.colocar(0.0); bpy.context.view_layer.update()
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
print("manopla E", tuple(round(x, 3) for x in MANOPLA["Left"]), "pedivela z", round(CENTRO.z, 3), "selim (subido) topo", round(SELIM_TOPO_JOGADOR.z, 3), "tubo topo", round(TOPO_TUBO.z, 3))
ergue = 0.047 + PEDAL_TOPO - 0.025 - 0.003
for H in (0.70, 0.72, 0.74, 0.76):
  for Y in (0.08, 0.11):
    pior = 0.0; tor = (0, 0); jmax = 0
    for q in range(0, 36, 3):
        th = 2 * math.pi * q / 36; zera()
        girar("Hips", QX(28.0), Vector((0, Y, H)) - cab_rest("Hips"))
        for L, sx in LADOS:
            falta, tg, phi = pe_no_pedal(L, th, Vector((0.45 * sx, -1.0, 0.25)).normalized(), ergue=ergue)
            pior = max(pior, falta); tor = (min(tor[0], tg), max(tor[1], tg))
            jmax = max(jmax, math.degrees((cab(f"{L}UpLeg") - cab(f"{L}Leg")).angle(cab(f"{L}Foot") - cab(f"{L}Leg"))))
    print(f"quadril z {H:.2f} y {Y:.2f}: falta {1000 * pior:.0f} mm, joelho até {jmax:.0f}°, tornozelo {tor[0]:.0f}..{tor[1]:.0f}°")
for inc in ((24, 38, 48), (28, 44, 56), (30, 50, 62)):
    zera(); girar("Hips", QX(inc[0]), Vector((0, 0.08, 0.74)) - cab_rest("Hips")); girar("Spine", QX((inc[0] + inc[1]) / 2)); girar("Spine1", QX(inc[1])); girar("Spine2", QX(inc[2]))
    bpy.context.view_layer.update(); om = cab("LeftArm"); print(inc, "ombro→manopla %.3f m (braço 0,45)" % (om - MANOPLA["Left"]).length)
zera()
for t in R.animation_data.nla_tracks: t.mute = False
