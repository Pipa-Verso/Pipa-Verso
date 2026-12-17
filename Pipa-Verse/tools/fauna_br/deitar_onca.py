# Onça deita (vídeo do esturro 86,5–90 s): chega cheirando → senta (traseira desce, jarretes no chão atrás das patas, frente reta)
# → patas da frente avançam em 2 passinhos, cotovelos dobram e o peito desce → esfinge (cabeça erguida olhando).
# on_deitar (84 q) + on_deitado (144 q, loop: respira, olha em volta, orelhas, ponta do rabo).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Onca_rig"]; g = bpy.data.objects["Onca"]; sc = bpy.context.scene
X = Vector((1, 0, 0)); Z = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
H = lambda n: REST[n].translation.copy()
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def lerp(a, b, t): return a + (b - a) * t
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
dirA = lambda a: Vector((0, -math.cos(math.radians(a)), math.sin(math.radians(a))))
def dirAY(a, yaw): return Quaternion(Z, math.radians(yaw)) @ dirA(a)
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
BARRIGA = [v.index for v in g.data.vertices if dom(v) in ("pelve", "lombar", "torax", "axila.E", "axila.D", "coxa.E", "coxa.D", "pescoco")]
TUDO = list(range(len(g.data.vertices)))
def malha_min(ids):
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); z = min(me.vertices[i].co.z for i in ids)
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return z
PSH = Vector((0.0095, -0.34, 0.55))            # pivô do corpo (ombros)
L_PV = (H("coxa.E") - PSH).length
PRM = dict(SD=globals().get("SD", 0.30), HD=globals().get("HD", 0.385), EH=globals().get("EH", 0.08), RB=globals().get("RB", -18.5), JZ=globals().get("JZ", 0.085), JX=0.04, JY=0.08, KX=0.3, KZ=0.3, CIN=0.02, PIN=0.05)   # calibrado pela malha (dei_val.py)   # quedas finais (ombro, quadril)
def angulo(sd, hd): return math.asin(max(-0.9, min(0.9, (hd - sd) / L_PV)))
def corpo(sd, hd):
    return Matrix.Translation(Vector((0, 0, -sd))) @ Matrix.Translation(PSH) @ Quaternion(X, -angulo(sd, hd)).to_matrix().to_4x4() @ Matrix.Translation(-PSH)
def pose(f_sent, f_deit, frente_passo=(0.0, 0.0), alt_pata=(0.0, 0.0), cab=(0, 0, 0), resp=0.0, rabo_t=0.0, orelhas=(0, 0)):
    """f_sent 0..1: senta (traseira desce); f_deit 0..1: frente desce; frente_passo[l] 0..1: pata da frente já avançou."""
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    sd = PRM["SD"] * ss(f_deit) + 0.04 * ss(f_sent) * (1 - ss(f_deit)); hd = PRM["HD"] * ss(f_sent)
    M = corpo(sd, hd); P["pelve"].matrix = Matrix.Translation(Vector((0, 0, 0.002 * resp))) @ M @ REST["pelve"]; bpy.context.view_layer.update()
    for nm, k in (("lombar", 0.35), ("torax", 0.65)):   # sentada: tórax mais em pé que a pelve
        Mn = P[nm].matrix.copy(); h = Mn.translation.copy()
        P[nm].matrix = Matrix.Translation(h) @ Quaternion(X, angulo(sd, hd) * k * (1 - ss(f_deit)) * 0.5 + math.radians(0.6 * resp)).to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mn
        bpy.context.view_layer.update()
    for i, (l, s) in enumerate((("E", 1), ("D", -1))):
        # frente: em pé → esfinge (cotovelo no chão sob o ombro, antebraço deitado à frente)
        om = P[f"escapula.{l}"].tail.copy(); a_, b_, m_ = COMP[f"braco.{l}"], COMP[f"antebraco.{l}"], COMP[f"mao.{l}"]
        pu0, bo0 = H(f"mao.{l}"), H(f"dedosf.{l}")
        cot1 = Vector((om.x - PRM.get("CIN", 0.02) * s, om.y + 0.09, PRM["EH"])); pu1 = Vector((om.x - PRM.get("PIN", 0.05) * s, cot1.y - math.sqrt(max(0, b_ * b_ - 0.0001)) * 0.99, PRM["EH"] - 0.01)); bo1 = pu1 + Vector((0, -1, -0.08)).normalized() * m_
        u = frente_passo[i]
        pu = pu0.lerp(pu1, u); bo = bo0.lerp(bo1, u); pu.z += alt_pata[i]; bo.z += alt_pata[i]
        hint = Vector((0, 1, 0)).lerp(Vector((0, 1, 0.6)).normalized(), u)
        cot = dois_ossos(om, pu, a_, b_, hint)
        for nm, aa, bb in ((f"braco.{l}", om, cot), (f"antebraco.{l}", cot, pu), (f"mao.{l}", pu, bo)):
            P[nm].matrix = apontar(nm, aa, bb); bpy.context.view_layer.update()
        dd = (REST[f"dedosf.{l}"].to_3x3() @ Vector((0, 1, 0))).normalized().lerp(Vector((0, -1, -0.05)).normalized(), u)
        P[f"dedosf.{l}"].matrix = apontar(f"dedosf.{l}", bo, bo + dd); bpy.context.view_layer.update()
        if f"axila.{l}" in P:
            P[f"axila.{l}"].rotation_quaternion = Quaternion((1, 0, 0, 0)).slerp(P[f"braco.{l}"].rotation_quaternion, 0.5); bpy.context.view_layer.update()
        # trás: pata AVANÇA e fica dobrada ao lado da barriga; jarrete deitado no chão sob/atrás do quadril; metatarso para a frente
        qd = P[f"coxa.{l}"].head.copy(); L1, L2, L3 = COMP[f"coxa.{l}"], COMP[f"perna.{l}"], COMP[f"canela.{l}"]
        J1 = Vector((qd.x + PRM.get("JX", 0.06) * s, qd.y + PRM.get("JY", 0.02), PRM["JZ"]))          # jarrete
        B1 = J1 + Vector((PRM.get("BX", 0.02) * s, -1, -0.02)).normalized() * L3                     # almofada à frente do jarrete
        b0, j0 = H(f"dedost.{l}"), H(f"canela.{l}"); u_ = ss(f_sent)
        bt = b0.lerp(B1, u_); jar = j0.lerp(J1, u_)
        if (jar - bt).length > 1e-6: jar = bt + (jar - bt).normalized() * L3
        hint = (H(f"perna.{l}") - (H(f"coxa.{l}") + j0) / 2).normalized().lerp(Vector((PRM.get("KX", 0.5) * s, -1, PRM.get("KZ", 0.3))).normalized(), u_).normalized()
        joe = dois_ossos(qd, jar, L1, L2, hint)
        for nm, aa, bb in ((f"coxa.{l}", qd, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bt)):
            P[nm].matrix = apontar(nm, aa, bb); bpy.context.view_layer.update()
        dd = (REST[f"dedost.{l}"].to_3x3() @ Vector((0, 1, 0))).normalized().lerp(Vector((0, -1, -0.03)).normalized(), u_)
        P[f"dedost.{l}"].matrix = apontar(f"dedost.{l}", bt, bt + dd); bpy.context.view_layer.update()
    an, ah, yaw = cab
    h0 = P["pescoco"].head.copy(); P["pescoco"].matrix = apontar("pescoco", h0, h0 + dirAY(an, yaw * 0.45)); bpy.context.view_layer.update()
    h1 = P["cabeca"].head.copy(); P["cabeca"].matrix = apontar("cabeca", h1, h1 + dirAY(ah, yaw)); bpy.context.view_layer.update()
    if "orelha.E" in P:
        for ln, s_, ow in (("E", 1, orelhas[0]), ("D", -1, orelhas[1])):
            P[f"orelha.{ln}"].rotation_quaternion = Quaternion(Vector((0, 1, 0)), math.radians(s_ * ow))
            P[f"olho.{ln}"].rotation_quaternion = Quaternion(Vector((0, 0, 1)), math.radians(max(-15, min(15, yaw * 0.3))))
        bpy.context.view_layer.update()
    for i in range(1, 7):   # rabo deita no chão curvando para o lado
        lat = rabo_t * [4, 10, 14, 16, 14, 10][i - 1]; dn = [-6, -2, 2, 6, 10, 14][i - 1] * (1 - rabo_t) + rabo_t * ([-14, 4, 6, 4, 2, 6][i - 1] + PRM["RB"] * [1.0, 0.6, 0.4, 0.3, 0.2, 0.1][i - 1])
        P[f"rabo{i}"].rotation_quaternion = Quaternion(Z, math.radians(lat)) @ Quaternion(X, math.radians(dn))
    bpy.context.view_layer.update()
CAB_DEIT = (12, -18, 0)
if globals().get("SO_AJUSTE"):
    PRM["SD"], PRM["HD"], PRM["EH"], PRM["RB"], PRM["JZ"] = 0.28, 0.33, 0.05, 0.0, 0.0
    TRAS = [v.index for v in g.data.vertices if dom(v) in ("pelve", "lombar", "coxa.E", "coxa.D")]
    ANTE = [v.index for v in g.data.vertices if dom(v).startswith(("antebraco", "mao", "dedosf"))]
    RAB = [v.index for v in g.data.vertices if dom(v).startswith("rabo")]
    CAN = [v.index for v in g.data.vertices if dom(v).startswith(("canela", "dedost"))]
    for it in range(24):
        pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1); P = arm.pose.bones
        om = P["escapula.E"].tail; cot = P["antebraco.E"].head; Lb = COMP["braco.E"]
        PRM["SD"] += ((om.z - cot.z) - 0.92 * Lb) * 0.7                       # braço quase vertical sobre o cotovelo
        PRM["HD"] += (malha_min(TRAS) - 0.003) * 0.6                          # barriga de trás encosta
        PRM["EH"] += (0.002 - malha_min(ANTE)) * 0.8
        PRM["RB"] += (0.003 - malha_min(RAB)) * 120
        PRM["JZ"] += (0.002 - malha_min(CAN)) * 0.8
    pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
    print("EH", round(PRM["EH"], 4), "RB", round(PRM["RB"], 2), "JZ", round(PRM["JZ"], 4), "| antebraço", round(malha_min(ANTE) * 1000, 1), "rabo", round(malha_min(RAB) * 1000, 1), "canela", round(malha_min(CAN) * 1000, 1), "trás", round(malha_min(TRAS) * 1000, 1))
    print("SD", round(PRM["SD"], 3), "HD", round(PRM["HD"], 3), "barriga", round(malha_min(BARRIGA) * 1000, 1), "mín geral", round(malha_min(TUDO) * 1000, 1))
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    low = sorted((me.vertices[i].co.z, dom(g.data.vertices[i])) for i in TUDO)[:10]
    print("mais baixos:", [(round(z * 1000, 1), n) for z, n in low])
else:
    def chave(f):
        for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
    def nova(n):
        a = bpy.data.actions.get(n)
        if a: bpy.data.actions.remove(a)
        a = bpy.data.actions.new(n); arm.animation_data.action = a; return a
    def onda(f, f0, d): return math.sin(math.pi * min(1, max(0, (f - f0) / d))) ** 2
    TD = 84; ac = nova("on_deitar"); RABO_IDS = [v.index for v in g.data.vertices if dom(v).startswith("rabo")]
    def params(f):
        fs_ = ss((f - 10) / 26); fd = ss((f - 38) / 34)
        uE = ss((f - 38) / 12) * 0.5 + ss((f - 54) / 12) * 0.5; uD = ss((f - 44) / 12) * 0.5 + ss((f - 60) / 12) * 0.5
        aE = 0.035 * (onda(f, 38, 12) + onda(f, 54, 12)); aD = 0.035 * (onda(f, 44, 12) + onda(f, 60, 12))
        cheira = ss(f / 14) * (1 - ss((f - 22) / 20))   # começa na cabeça do parado (q0), abaixa devagar, depois sobe
        an = lerp(lerp(-8, -30, cheira), CAB_DEIT[0], ss((f - 46) / 34)); ah = lerp(lerp(-32, -60, cheira), CAB_DEIT[1], ss((f - 46) / 34))
        yaw = 14 * math.sin(math.pi * min(1, max(0, (f - 66) / 18)))
        return (fs_, fd, (uE, uD), (aE, aD), (an, ah, yaw), 0, fs_, (0, 0))
    rb0 = PRM["RB"]; RBF = []
    for f in range(TD + 1):   # passada 1: quanto o rabo precisa subir em cada quadro
        PRM["RB"] = rb0
        for _ in range(10):
            pose(*params(f)); zr = malha_min(RABO_IDS)
            if zr >= 0.004: break
            PRM["RB"] -= (0.006 - zr) * 120
        RBF.append(PRM["RB"])
    M = [min(RBF[max(0, i - 5):i + 6]) for i in range(TD + 1)]                     # janela: o mais erguido por perto
    w = [math.exp(-(k / 2.5) ** 2) for k in range(-6, 7)]
    RBS = [min(M[i], sum(M[min(TD, max(0, i + k))] * w[k + 6] for k in range(-6, 7)) / sum(w)) for i in range(TD + 1)]
    for f in range(TD + 1):   # passada 2: grava com a curva suave
        PRM["RB"] = RBS[f]; pose(*params(f)); chave(f)
    PRM["RB"] = rb0
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TD
    TS = 144; ac2 = nova("on_deitado")
    TRL = [(0, 0), (16, 0), (36, 40), (58, 40), (74, 0), (92, -30), (112, -30), (128, 0), (144, 0)]
    def yawt(f):
        for (f0, y0), (f1, y1) in zip(TRL, TRL[1:]):
            if f0 <= f <= f1: return lerp(y0, y1, ss((f - f0) / max(1, f1 - f0)))
        return 0
    for f in range(TS + 1):
        fase = f / TS; yaw = yawt(f); r = math.sin(2 * math.pi * 4 * fase); tw = 8 * math.sin(2 * math.pi * 3 * fase) ** 9
        pose(1, 1, (1, 1), (0, 0), (CAB_DEIT[0] + 0.6 * r, CAB_DEIT[1] + 1.5 * math.sin(2 * math.pi * 2 * fase), yaw), r, 1,
             (max(0, -yaw) / 40 * 30 + tw, max(0, yaw) / 40 * 30 - tw * 0.5))
        for i in (5, 6):   # ponta do rabo bate devagar
            pb = arm.pose.bones[f"rabo{i}"]; pb.rotation_quaternion = Quaternion(Z, math.radians(10 * math.sin(2 * math.pi * 3 * fase) * (0.6 if i == 5 else 1.0))) @ pb.rotation_quaternion
        bpy.context.view_layer.update(); chave(f)
    ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TS - 1; ac2.use_cyclic = True
    bpy.ops.wm.save_mainfile(); print("on_deitar", TD, "q | on_deitado", TS, "q | SD", PRM["SD"], "HD", PRM["HD"])
