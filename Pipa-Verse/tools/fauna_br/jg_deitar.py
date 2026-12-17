# Jaguar deita de barriga (esfinge) — mesma coreografia aprovada na onça antiga (vídeo do esturro 86,5–90 s):
# cheira → senta (traseira desce, patas de trás avançam dobradas ao lado da barriga, jarrete no chão) → patas da frente avançam
# em 2 passinhos, cotovelo no chão, peito desce → esfinge, cabeça erguida olhando. jg_deitar (84 q) + jg_deitado (144 q, loop).
# Tudo no mundo a partir da pose neutra (jg_parado_a_APROVADA q0); alturas calibradas pela MALHA.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
MW = arm.matrix_world; MWi = MW.inverted(); X = Vector((1, 0, 0)); Y = Vector((0, 1, 0)); Z = Vector((0, 0, 1)); P = arm.pose.bones
arm.animation_data.action = bpy.data.actions["jg_parado_a_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update()
NEUTRO = {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy(), pb.scale.copy()) for pb in P}
W0 = {pb.name: (MW @ pb.matrix).copy() for pb in P}; H0 = lambda n: W0[n].translation.copy()
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def lerp(a, b, t): return a + (b - a) * t
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-5); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
def mundo(n): return MW @ P[n].matrix
def por(n, Mw): P[n].matrix = MWi @ Mw; bpy.context.view_layer.update()
def girar_mundo(n, q, piv=None):
    Mw = mundo(n); h = Mw.translation.copy() if piv is None else piv
    por(n, Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mw)
def apontar(n, alvo_dir, prox):
    h = MW @ P[n].head; ref = (MW @ P[prox].head) - h
    girar_mundo(n, ref.normalized().rotation_difference(alvo_dir.normalized()), h)
def orient(n, q_mundo):   # orientação no mundo (mantendo posição e escala)
    Mc = mundo(n); por(n, Matrix.LocRotScale(Mc.translation, q_mundo, Mc.to_scale()))
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
GR = {}
for v in g.data.vertices: GR.setdefault(dom(v), []).append(v.index)
def grupo(*pre): return [i for k, ids in GR.items() if any(p in k for p in pre) for i in ids]
BARRIGA = grupo("Root_M", "Spine1", "Spine2", "Spine3", "Chest", "Breath", "Hip_", "Scapula")
FRENTE = grupo("Chest", "Breath", "Spine3", "Scapula", "Spine2")
TRAS = grupo("Root_M", "Spine1", "Hip_")
ANTE = grupo("Elbow_", "Wrist_", "Finger")
CANELA = grupo("Ankle_", "Toe")
RABO = grupo("Tail")
TUDO = list(range(len(g.data.vertices)))
def malha_min(ids):
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); z = min((g.matrix_world @ me.vertices[i].co).z for i in ids)
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return z
FR = {"L": ("Shoulder_L_0144", "Elbow_L_0145", "Wrist_L_0146", "Fingers1_L_0147"), "R": ("Shoulder_R_0112", "Elbow_R_0113", "Wrist_R_0114", "Fingers1_R_0115")}
TR = {"L": ("Hip_L_0220", "Knee_L_0221", "Ankle_L_0222", "Toes1_L_0223"), "R": ("Hip_R_0186", "Knee_R_0187", "Ankle_R_0188", "Toes1_R_00")}
LEN = {k: ((H0(b) - H0(a)).length, (H0(c) - H0(b)).length, (H0(d) - H0(c)).length) for k, (a, b, c, d) in list(FR.items()) + [("T" + l, v) for l, v in TR.items()]}
LENF = {l: LEN[l] for l in "LR"}; LENT = {l: LEN["T" + l] for l in "LR"}
PSH = (H0("Shoulder_L_0144") + H0("Shoulder_R_0112")) / 2; L_PV = (((H0("Hip_L_0220") + H0("Hip_R_0186")) / 2) - PSH).length
PRM = dict(SD=0.2723, HD=0.19, EH=0.1211, XP=0.10, JZ=0.0618, JX=0.04, JY=0.08, KX=0.3, KZ=0.3, CIN=0.02, PIN=0.04, RB=16.5)   # calibrado pela malha (jz_scan.py, jz_rb.py)
PRM.update(globals().get("PRM_D", {}))
def neutro():
    for pb in P: q, l, s_ = NEUTRO[pb.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = l; pb.scale = s_
    bpy.context.view_layer.update()
def angulo(sd, hd): return math.asin(max(-0.9, min(0.9, (hd - sd) / L_PV)))
def pose(f_sent, f_deit, passo=(0.0, 0.0), alt=(0.0, 0.0), cab=(0.0, 0.0, 0.0), resp=0.0, rabo_t=0.0, orelhas=(0.0, 0.0)):
    neutro()
    sd = PRM["SD"] * ss(f_deit) + 0.04 * ss(f_sent) * (1 - ss(f_deit)); hd = PRM["HD"] * ss(f_sent); ang = angulo(sd, hd)
    Mb = Matrix.Translation(Vector((0, 0, -sd + 0.002 * resp))) @ Matrix.Translation(PSH) @ Quaternion(X, ang).to_matrix().to_4x4() @ Matrix.Translation(-PSH)
    por("Root_M_05", Mb @ mundo("Root_M_05"))
    h = MW @ P["Chest_M_09"].head   # sentada: peito mais em pé que a pelve
    girar_mundo("Chest_M_09", Quaternion(X, -ang * 0.45 * (1 - ss(f_deit)) + math.radians(0.6 * resp)), h)
    for i, l in enumerate("LR"):
        s = 1 if l == "L" else -1; a, b, c, d = FR[l]; La, Lb, Lc = LENF[l]
        om = MW @ P[a].head; u = passo[i]
        XC = PRM.get("XP", 0.09) * s; cot1 = Vector((XC + 0.01 * s, om.y + 0.08, PRM["EH"])); pu1 = Vector((XC, cot1.y - Lb * 0.99, PRM["EH"] - 0.01))
        bo1 = pu1 + Vector((0, -1, -0.08)).normalized() * Lc
        pu0, bo0 = H0(c), H0(d); pu = pu0.lerp(pu1, u); bo = bo0.lerp(bo1, u); pu.z += alt[i]; bo.z += alt[i]
        hint = (H0(b) - (H0(a) + H0(c)) / 2).normalized().lerp(Vector((0, 1, 0.6)).normalized(), u).normalized()
        cot = dois_ossos(om, pu, La, Lb, hint)
        apontar(a, cot - om, b); apontar(b, pu - (MW @ P[b].head), c)
        orient(c, W0[c].to_quaternion()); apontar(c, bo - (MW @ P[c].head), d)
        qf = W0[d].to_quaternion(); orient(d, Quaternion(X, math.radians(-8 * u)) @ qf)   # dedos da frente deitados no chão
        # trás: pata avança dobrada ao lado da barriga; jarrete no chão; dedos deitados
        a, b, c, d = TR[l]; L1, L2, L3 = LENT[l]; qd = MW @ P[a].head
        J1 = Vector((qd.x + PRM["JX"] * s, qd.y + PRM["JY"], PRM["JZ"])); B1 = J1 + Vector((0.02 * s, -1, -0.02)).normalized() * L3
        b0, j0 = H0(d), H0(c); u_ = ss(f_sent)
        bt = b0.lerp(B1, u_); jar = j0.lerp(J1, u_); jar = bt + (jar - bt).normalized() * L3
        hint = (H0(b) - (H0(a) + j0) / 2).normalized().lerp(Vector((PRM["KX"] * s, -1, PRM["KZ"])).normalized(), u_).normalized()
        joe = dois_ossos(qd, jar, L1, L2, hint)
        apontar(a, joe - qd, b); apontar(b, jar - (MW @ P[b].head), c); orient(c, W0[c].to_quaternion()); apontar(c, bt - (MW @ P[c].head), d)
        orient(d, W0[d].to_quaternion())
    an, ah, yaw = cab
    for n, kp, ky, base in (("Neck_M_010", 0.35, 0.3, an), ("Neck1_M_011", 0.25, 0.3, an), ("Head_M_013", 0.4, 0.4, ah)):
        girar_mundo(n, Quaternion(Z, math.radians(yaw * ky)) @ Quaternion(X, math.radians(base * kp)), MW @ P[n].head)
    for ln, o_ in (("L", orelhas[0]), ("R", orelhas[1])):
        n = "Ear1_L_0103" if ln == "L" else "Ear4_R_0106"
        if abs(o_) > 0.01: girar_mundo(n, Quaternion(Z, math.radians(o_ * (1 if ln == "L" else -1))))
    TAIL = ("Tail0_M_0208", "Tail7_M_0209", "Tail8_M_0210", "Tail9_M_0211", "Tail10_M_0212", "Tail11_M_0213", "Tail12_M_0214", "Tail13_M_0215", "Tail14_M_0216", "Tail15_M_0200", "Tail16_M_0218")
    for i, n in enumerate(TAIL):
        girar_mundo(n, Quaternion(Z, math.radians(rabo_t * 9 * min(1, i / 3))) @ Quaternion(X, math.radians(rabo_t * PRM["RB"] * max(0, 1 - i / 6))))
CAB_DEIT = globals().get("CAB_D", (-30, -8, 0))   # pescoço/cabeça ERGUIDOS (negativo = sobe) na esfinge
if globals().get("CALIBRA", False):
    for it in range(30):
        pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
        PRM["EH"] += (0.002 - malha_min(ANTE)) * 0.8; PRM["JZ"] += (0.002 - malha_min(CANELA)) * 0.8
        PRM["SD"] += (malha_min(FRENTE) - 0.003) * 0.6; PRM["HD"] += (malha_min(TRAS) - 0.003) * 0.6
        PRM["RB"] += (0.003 - malha_min(RABO)) * 150 * PRM.get("SRB", 1)
    pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
    print("PRM", {k: round(v, 4) for k, v in PRM.items()})
    print("mín (mm): frente %.1f trás %.1f antebraço %.1f canela %.1f rabo %.1f geral %.1f" % tuple(malha_min(x) * 1000 for x in (FRENTE, TRAS, ANTE, CANELA, RABO, TUDO)))
if globals().get("GERAR", False):
    def chave(f):
        for pb in P: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f); pb.keyframe_insert("scale", frame=f)
    def nova(n):
        a = bpy.data.actions.get(n)
        if a: bpy.data.actions.remove(a)
        a = bpy.data.actions.new(n); arm.animation_data.action = a; return a
    def onda(f, f0, d): return math.sin(math.pi * min(1, max(0, (f - f0) / d))) ** 2
    TD = 84
    def params(f):
        fs_ = ss((f - 10) / 26); fd = ss((f - 38) / 34)
        uE = ss((f - 38) / 12) * 0.5 + ss((f - 54) / 12) * 0.5; uD = ss((f - 44) / 12) * 0.5 + ss((f - 60) / 12) * 0.5
        aE = 0.035 * (onda(f, 38, 12) + onda(f, 54, 12)); aD = 0.035 * (onda(f, 44, 12) + onda(f, 60, 12))
        cheira = ss(f / 14) * (1 - ss((f - 22) / 20))
        an = lerp(lerp(0, 25, cheira), CAB_DEIT[0], ss((f - 46) / 34)); ah = lerp(lerp(0, 30, cheira), CAB_DEIT[1], ss((f - 46) / 34))
        yaw = 14 * math.sin(math.pi * min(1, max(0, (f - 66) / 18)))
        return (fs_, fd, (uE, uD), (aE, aD), (an, ah, yaw), 0, fs_, (0, 0))
    rb0 = PRM["RB"]; RBF = []
    for f in range(TD + 1):   # rabo: quanto precisa curvar em cada quadro para não entrar no chão
        PRM["RB"] = rb0 * ss((f - 10) / 26) if False else rb0
        for _ in range(12):
            pose(*params(f)); zr = malha_min(RABO)
            if zr >= 0.003: break
            PRM["RB"] += (0.005 - zr) * 120
        RBF.append(PRM["RB"])
    M = [max(RBF[max(0, i - 5):i + 6]) for i in range(TD + 1)]; wg = [math.exp(-(k / 2.5) ** 2) for k in range(-6, 7)]
    RBS = [max(M[i], sum(M[min(TD, max(0, i + k))] * wg[k + 6] for k in range(-6, 7)) / sum(wg)) for i in range(TD + 1)]
    ac = nova("jg_deitar")
    for f in range(TD + 1): PRM["RB"] = RBS[f]; pose(*params(f)); chave(f)
    PRM["RB"] = rb0
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TD
    TS = 144; ac2 = nova("jg_deitado")
    TRL = [(0, 0), (16, 0), (36, 40), (58, 40), (74, 0), (92, -30), (112, -30), (128, 0), (144, 0)]
    def yawt(f):
        for (f0, y0), (f1, y1) in zip(TRL, TRL[1:]):
            if f0 <= f <= f1: return lerp(y0, y1, ss((f - f0) / max(1, f1 - f0)))
        return 0
    for f in range(TS + 1):
        fase = f / TS; yaw = yawt(f); r = math.sin(2 * math.pi * 4 * fase); tw = 8 * math.sin(2 * math.pi * 3 * fase) ** 2
        pose(1, 1, (1, 1), (0, 0), (CAB_DEIT[0] + 1.0 * r, CAB_DEIT[1] + 2 * math.sin(2 * math.pi * 2 * fase), yaw), r, 1,
             (max(0, -yaw) / 40 * 30 + tw, max(0, yaw) / 40 * 30 + tw * 0.5))
        for i, n in enumerate(("Tail14_M_0216", "Tail15_M_0200", "Tail16_M_0218")):   # ponta do rabo bate devagar
            girar_mundo(n, Quaternion(Z, math.radians(-12 * math.sin(2 * math.pi * 3 * fase) ** 2 * (0.5 + 0.25 * i))))
        chave(f)
    ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TS - 1; ac2.use_cyclic = True
    bpy.ops.wm.save_mainfile(); print("jg_deitar", TD, "q | jg_deitado", TS, "q | rabo RB máx", round(max(RBS), 1))
