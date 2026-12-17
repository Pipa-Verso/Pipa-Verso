import bpy
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
bpy.app.driver_namespace["clipes_motorista"] = ["__nenhum__"]
g = {"__name__": "__x__", "bpy": bpy}; exec(compile(open(D + r"\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), g)
bpy.app.driver_namespace["clipes_motorista"] = None
G = g["G"]; O = g["O"]; P = g["P"]
for o in [G] + list(g["PECA"].values()):
    if o.animation_data:
        o.animation_data.action = None
        for t in o.animation_data.nla_tracks: t.mute = True
print("O", tuple(round(x, 3) for x in O), "G", tuple(round(x, 3) for x in G.matrix_world.translation))
for k in ("Pedal_Acel", "Pedal_Freio"):
    b, n = g["ponto_sapata"](k); print(k, "sapata", tuple(round(x, 3) for x in b - O), "normal", tuple(round(x, 2) for x in n), "SAP local", tuple(round(x, 3) for x in g["SAP"][k][0]))
cal, b = g["pe_no_pedal"]("Right", "Pedal_Acel"); print("alvo calcanhar", tuple(round(x, 3) for x in cal - O), "bola", tuple(round(x, 3) for x in b - O))
est = g["CLIPES"]["dirigir_onibus"][1](0); g["quadro"](0.0, est)
for bn in ("Hips", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"): print(bn, tuple(round(x, 3) for x in P(bn) - O))
print("tornozelo", round(g["flexao"]("Right"), 1))
import math
from mathutils import Quaternion
F, U, L, EIXO = g["F"], g["U"], g["L"], g["EIXO"]
d = (b - cal).normalized(); ang0 = math.atan2(d.dot(U), d.dot(F))
print("F", tuple(round(x,2) for x in F), "U", tuple(round(x,2) for x in U), "EIXO", tuple(round(x,2) for x in EIXO), "ang0 graus", round(math.degrees(ang0),1), "ANK_BOLA", round(g["ANK_BOLA"],3), "H_TORN", round(g["H_TORN"],3))
for ang in (ang0, ang0 - math.radians(20), 0.0):
    Rq = Quaternion(EIXO, ang); t = b + Rq @ (-F * g["ANK_BOLA"] + U * (g["H_TORN"] - 0.012))
    polo = P("RightUpLeg") + F * 0.6 + U * 0.35 + L * -0.12
    g["ik2"]("RightUpLeg", "RightLeg", "RightFoot", t, polo)
    print("ang %.0f alvo tornozelo" % math.degrees(ang), tuple(round(x, 3) for x in t - O), "obtido", tuple(round(x, 3) for x in P("RightFoot") - O), "erro %.3f" % (P("RightFoot") - t).length, "quadril-alvo %.3f" % (t - P("RightUpLeg")).length)
