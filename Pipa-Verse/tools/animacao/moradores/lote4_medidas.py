# medidas da pose de pé APROVADA para o lote 4 (só lê, não grava nada)
import bpy, math
from mathutils import Vector
LIB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_corpo.py"
exec(compile(open(LIB, encoding="utf-8").read(), LIB, "exec"), globals())
LIBB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_braco.py"
exec(compile(open(LIBB, encoding="utf-8").read(), LIBB, "exec"), globals())
for pb in G.pose.bones: pb.matrix_basis = FIMB[pb.name].copy()
upd()
def r(v): return tuple(round(c, 3) for c in v)
def loc(p): v = p - O; return (round(v.dot(F), 3), round(v.dot(L), 3), round(v.z, 3))
print("O", r(O), "F", r(F), "L", r(L), "EIXO", r(EIXO))
print("HZ_FIM", round(HZ_FIM, 3), "X_PE", round(X_PE, 3), "LAT_FIM", round(LAT_FIM, 3), "X_FIM", round(X_FIM, 3), "D_BOLA", round(D_BOLA, 3))
print("COXA", round(COXA, 3), "CANELA", round(CANELA, 3), "BRACO", {l: (round(BRACO0[l]['la'], 3), round(BRACO0[l]['lb'], 3)) for l in BRACO0})
for b in ("Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightHand"):
    print(b, loc(P(b)))
print("Head tail", loc(G.matrix_world @ G.pose.bones["Head"].tail))
vs, _, fv, _ = malha()
pe = [v for i, v in enumerate(vs) if DONO[i].startswith(("LeftFoot", "LeftToeBase"))]
print("pé E: min z", round(min(v.z for v in pe) - O.z, 4), "x tras", round(min((v - O).dot(F) for v in pe), 3), "x frente", round(max((v - O).dot(F) for v in pe), 3))
baixo = [v for v in pe if v.z - O.z < 0.012]
print("pé E apoiado: x de", round(min((v - O).dot(F) for v in baixo), 3), "a", round(max((v - O).dot(F) for v in baixo), 3))
print("rosto z", round(max(v.z for v in fv) - O.z, 3), round(min(v.z for v in fv) - O.z, 3), "frente do rosto x", round(max((v - O).dot(F) for v in fv), 3))
# joelho de pé
for l in ("Left", "Right"):
    a = (P(l + "Leg") - P(l + "UpLeg")); b = (P(l + "Foot") - P(l + "Leg")); print(l, "joelho dobrado", round(math.degrees(a.angle(b)), 1), "quadril->tornozelo", round((P(l + "Foot") - P(l + "UpLeg")).length, 3))
print("ANK_DA_BOLA", r(g["ANK_DA_BOLA"]), "H_ANK", round(g["H_ANK"], 3))
