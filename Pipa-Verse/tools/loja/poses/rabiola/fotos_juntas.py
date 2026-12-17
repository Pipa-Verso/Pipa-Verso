import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; Wa = G.matrix_world
def PH(b): return Wa @ G.pose.bones[b].head
U = Vector((0, 0, 1))
F = (PH("LeftToeBase") - PH("LeftFoot")); F.z = 0; F.normalize()
L = (PH("LeftUpLeg") - PH("RightUpLeg")); L.z = 0; L.normalize()
pin = (PH("RightHandIndex3") + PH("RightHandThumb3")) * 0.5
VISTAS = {
    "rabiola_zoom_pinca": (pin, (F * 0.5 - L * 0.6 + U * 0.1).normalized() * 0.16, 35),
    "rabiola_zoom_pinca_baixo": (pin, (F * 0.7 + L * 0.2 - U * 0.5).normalized() * 0.16, 35),
    "rabiola_zoom_mao_esq": (PH("LeftHandMiddle1"), (F * 0.6 + L * 0.5 + U * 0.6).normalized() * 0.20, 35),
    "rabiola_zoom_punho_dir": (PH("RightHand"), (-L * 0.8 + U * 0.3 + F * 0.2).normalized() * 0.28, 35),
    "rabiola_zoom_punho_esq": (PH("LeftHand"), (L * 0.8 - U * 0.2 + F * 0.3).normalized() * 0.28, 35),
    "rabiola_zoom_cotovelos": ((PH("LeftForeArm") + PH("RightForeArm")) * 0.5, (-F) * 0.9 + U * 0.2, 35),
}
exec(open("D:/Pipa Verse/Pipa-Verse/tools/loja/poses/rabiola/fotos.py", encoding="utf-8").read())
