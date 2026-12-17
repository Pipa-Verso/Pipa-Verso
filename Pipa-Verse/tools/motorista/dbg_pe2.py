import bpy, math
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
bpy.app.driver_namespace["clipes_motorista"] = ["__nenhum__"]
src = open(D + r"\dirigir_clipes.py", encoding="utf-8").read()
g = {"__name__": "__x__", "bpy": bpy}; exec(compile(src, "dirigir_clipes.py", "exec"), g)
bpy.app.driver_namespace["clipes_motorista"] = None
from mathutils import Quaternion
G = g["G"]; G.animation_data.action = None
est = g["troca"](1, 2)(12); g["quadro"](0.2, est)                     # pose do quadro 12 (embreagem no fundo)
cal, bola = g["pe_no_pedal"]("Left", "Pedal_Embr")
EIXO, F, U, ANK, HT, ik2, P, Wm, setW, RF, L, C = g["EIXO"], g["F"], g["U"], g["ANK_BOLA"], g["H_TORN"], g["ik2"], g["P"], g["Wm"], g["setW"], g["RF"], g["L"], g["C"]
from mathutils import Matrix
print("bola na sapata", tuple(round(x, 3) for x in bola - g["O"]), "quadril", tuple(round(x, 3) for x in P("Hips") - g["O"]), "dist quadril-bola %.3f" % (P("LeftUpLeg") - bola).length)
for a in range(-40, 81, 10):
    ang = math.radians(a); Rq = Quaternion(EIXO, ang)
    torn = bola + Rq @ (-F * ANK + U * (HT - 0.012)); polo = P("LeftUpLeg") + F * 0.6 + U * 0.35 + L * C.get("joelho_esq_fora", 0.12)
    e = ik2("LeftUpLeg", "LeftLeg", "LeftFoot", torn, polo)
    Mf = Wm("LeftFoot"); Rn = (Rq.to_matrix() @ RF["Left"]).to_4x4(); Rn.translation = Mf.translation; setW("LeftFoot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    print("pé %+d° -> tornozelo %+.1f, erro IK %.3f" % (a, g["flexao"]("Left"), e))
