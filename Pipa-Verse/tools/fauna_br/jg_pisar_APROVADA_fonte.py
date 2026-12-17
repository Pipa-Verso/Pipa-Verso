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
    g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
    dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
    PATA = {"FL": "_L_", "FR": "_R_"}; IDS = {k: [v.index for v in g.data.vertices if any(x in dom(v) for x in ("Finger", "Wrist")) and s in dom(v) + "_"] for k, s in PATA.items()}
    LIFT = {k: [0.0] * (T + 1) for k in CAD}; rel = {}
    for f in range(T + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        for k, ids in IDS.items(): LIFT[k][f] = max(0.0, 0.002 - min((g.matrix_world @ me.vertices[i].co).z for i in ids))
        g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    for k in IDS:
        c = LIFT[k]; Mx = [max(c[max(0, i - 4):i + 5]) for i in range(T + 1)]; w_ = [math.exp(-(j / 2.5) ** 2) for j in range(-6, 7)]
        LIFT[k] = [max(Mx[i], sum(Mx[min(T, max(0, i + j))] * w_[j + 6] for j in range(-6, 7)) / sum(w_)) for i in range(T + 1)]
        rel[k] = round(max(LIFT[k]) * 1000, 1)
    print(nome, "pata erguida no máx (mm):", rel)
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
