# Jaguar (rig AdvancedSkeleton): onde a pata anda rente ao chão (deslize da animação original), vira PASSO: a pata sobe num arco
# proporcional à distância e pousa no ponto original. IK de 2 ossos (Shoulder→Elbow→Wrist / Hip→Knee→Ankle), cotovelo/joelho no
# plano original, pata (Wrist/Ankle e dedos) com a mesma orientação no mundo. Grava por cima da ação.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
MW = arm.matrix_world; MWi = MW.inverted()
CAD = {"FL": ("Shoulder_L_0144", "Elbow_L_0145", "Wrist_L_0146"), "FR": ("Shoulder_R_0112", "Elbow_R_0113", "Wrist_R_0114"),
       "TL": ("Hip_L_0220", "Knee_L_0221", "Ankle_L_0222"), "TR": ("Hip_R_0186", "Knee_R_0187", "Ankle_R_0188")}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-5); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
def girar_para(pb, novo_dir):
    """gira o osso (no mundo) em torno da cabeça para que aponte para novo_dir; filhos acompanham."""
    Mw = MW @ pb.matrix; h = Mw.translation.copy(); d = (Mw.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = d.rotation_difference(novo_dir.normalized())
    Mn = Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mw
    pb.matrix = MWi @ Mn; bpy.context.view_layer.update()
for nome in globals().get("ACOES", ("jg_parado_a", "jg_espreguicar", "jg_parado_b")):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_end); P = arm.pose.bones
    def prof(b): return 0 if b.parent is None else 1 + prof(b.parent)
    ORD = sorted(P, key=lambda pb: prof(pb.bone))
    TRAJ = {k: [] for k in CAD}; ORIG = []
    for f in range(T + 1):
        sc.frame_set(f); bpy.context.view_layer.update()
        ORIG.append({pb.name: pb.matrix.copy() for pb in P})
        for k, (a, b, c) in CAD.items():
            TRAJ[k].append(dict(raiz=MW @ P[a].head, meio=MW @ P[b].head, ponta=MW @ P[c].head, rotp=(MW @ P[c].matrix).to_quaternion()))
    LIFT = {k: [0.0] * (T + 1) for k in CAD}; rel = {}
    for k in CAD:
        v = [0.0] + [((TRAJ[k][f]["ponta"] - TRAJ[k][f - 1]["ponta"]) * Vector((1, 1, 0))).length for f in range(1, T + 1)]
        mov = [x > 0.001 for x in v]; f = 0; passos = []
        while f <= T:
            if mov[f]:
                a = f
                while f <= T and mov[f]: f += 1
                b = min(T, f); a = max(0, a - 3); b = min(T, b + 3)
                dist = ((TRAJ[k][b]["ponta"] - TRAJ[k][a]["ponta"]) * Vector((1, 1, 0))).length
                if dist > 0.02:
                    h = max(0.025, min(0.07, 0.4 * dist)); passos.append((a, b, round(dist, 3)))
                    for i in range(a, b + 1): LIFT[k][i] = max(LIFT[k][i], h * abs(math.sin(math.pi * (i - a) / max(1, b - a))) ** 1.5)
            else: f += 1
        rel[k] = passos
    print(nome, "passos (início, fim, distância m):", rel)
    for f in range(T + 1):
        sc.frame_set(f); bpy.context.view_layer.update()   # pose original do quadro (já está na ação)
        for k, (a, b, c) in CAD.items():
            if LIFT[k][f] <= 1e-4: continue
            tj = TRAJ[k][f]; alvo = tj["ponta"] + Vector((0, 0, LIFT[k][f]))
            raiz = MW @ P[a].head; La = (TRAJ[k][f]["meio"] - TRAJ[k][f]["raiz"]).length; Lb = (TRAJ[k][f]["ponta"] - TRAJ[k][f]["meio"]).length
            hint = (tj["meio"] - (tj["raiz"] + tj["ponta"]) / 2)
            meio = dois_ossos(raiz, alvo, La, Lb, hint if hint.length > 1e-6 else Vector((0, 1, 0)))
            girar_para(P[a], meio - raiz); girar_para(P[b], alvo - (MW @ P[b].head))
            Mc = MW @ P[c].matrix; Mn = tj["rotp"].to_matrix().to_4x4(); Mn.translation = Mc.translation   # pata com a orientação original
            P[c].matrix = MWi @ Mn; bpy.context.view_layer.update()
        for pb in P:
            pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
bpy.ops.wm.save_mainfile()
