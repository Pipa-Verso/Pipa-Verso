# LEVANTAR DE COSTAS (15/10/2026) — referência GTA IV: ragdoll_trans_back/inj_back_to_default (17 q) + get_up_back/get_up_normal (85 q),
# 30 fps (= fps do projeto). NÃO copia curvas: nossas chaves com o mesmo tempo, as mesmas fases e as poses-chave medidas na ficha
# (referencia/gta4_anim/luta.json). Método = o do reacao_levantar APROVADO (05/10): splines no tempo + IK, contato no chão medido na MALHA.
# Quadros (nossos = GTA):  0 deitado de costas natural | 0-16 apoia nas mãos e ergue o tronco (inj_back_to_default: tronco -92° -> -49°)
#   16-24 antecipação: puxa os joelhos (80°), gira o tronco p/ a mão direita, braço esquerdo vai à frente (get_up q0-8)
#   26 pé D planta (GTA q10) | 27-30 mão D empurra o chão (q11-14) | 30 pé E planta e a bunda sai do chão (q14)
#   40-42 agachamento fundo: pelve 0,39-0,50 m, tronco 36-41° à frente, braços à frente (q24-26, pico)
#   54 de pé (q38: pelve 0,957 no GTA) | 54-100 recuperação até a pose de pé neutra (q38-84)
# LEI do pé: no GTA o tornozelo passa de 20° p/ cima (29°) — aqui o calcanhar sobe até a dorsiflexão ficar ≤ 18°.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
ss = g["ss"]; lerp = g["lerp"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
D_BOLA = g["D_BOLA"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
G.animation_data.use_nla = False
if bpy.context.screen and bpy.context.screen.is_animation_playing:
    w_ = bpy.context.window_manager.windows[0]; a_ = [a for a in w_.screen.areas if a.type == 'VIEW_3D'][0]
    with bpy.context.temp_override(window=w_, area=a_): bpy.ops.screen.animation_cancel(restore_frame=False)
CHAO = O.z
NOME = globals().get("NOME_ACAO", "levantar_de_costas")
def V(f, lat, z): return O + F * f + L * lat + U * (z - O.z)
def fora_de(l): return L if l == "Left" else -L
def lado(l): return 1.0 if l == "Left" else -1.0

def spline(knots, t):
    if t <= knots[0][0]: return knots[0][1] * 1.0
    if t >= knots[-1][0]: return knots[-1][1] * 1.0
    i = max(k for k in range(len(knots) - 1) if knots[k][0] <= t)
    (t0, v0), (t1, v1) = knots[i], knots[i + 1]
    def tang(k):
        if k == 0 or k == len(knots) - 1: return v0 * 0.0
        (ta, va), (tb, vb) = knots[k - 1], knots[k + 1]
        return (vb - va) / (tb - ta)
    m0, m1 = tang(i), tang(i + 1); h = t1 - t0; x = (t - t0) / h
    return v0 * (2 * x ** 3 - 3 * x ** 2 + 1) + m0 * ((x ** 3 - 2 * x ** 2 + x) * h) + v1 * (-2 * x ** 3 + 3 * x ** 2) + m1 * ((x ** 3 - x ** 2) * h)
def suave(knots, t):
    if t <= knots[0][0]: return knots[0][1]
    for (t0, v0), (t1, v1) in zip(knots, knots[1:]):
        if t <= t1: return v0 + (v1 - v0) * ss((t - t0) / (t1 - t0))
    return knots[-1][1]

def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0
def tz_real(l):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = (P(l + "ToeBase") - P(l + "Foot")); pe = pe - EIXO * pe.dot(EIXO); pe.normalize()
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - TZ0
for pb in G.pose.bones: pb.matrix_basis.identity()
upd(); TZ0 = 0.0; TZ0 = tz_real("Left")
PERNA = (P("LeftLeg") - P("LeftUpLeg")).length + (P("LeftFoot") - P("LeftLeg")).length

# ---------------------------------------------------------------- roteiro (30 fps; quadro nosso = quadro GTA + 16 no get_up)
N = 101
SAI = 30                                        # a bunda sai do chão (GTA get_up q14)
LAT_PE = 0.085; HZ0 = 0.725; BRACO = 0.385
QF = [(0, -0.60), (16, -0.60), (24, -0.585), (30, -0.53), (36, -0.41), (40, -0.31), (42, -0.28), (48, -0.19), (54, -0.145),
      (70, -0.125), (100, -0.12)]
HZ = [(0, 0.10), (8, 0.095), (16, 0.09), (20, 0.088), (24, 0.084), (28, 0.07), (30, 0.085), (34, 0.20), (38, 0.33), (40, 0.39), (42, 0.45), (46, 0.58),
      (50, 0.665), (54, 0.70), (64, 0.716), (80, 0.723), (100, HZ0)]
QP = [(0, 88.0), (4, 86.0), (14, 50.0), (17, 46.0), (24, 36.0), (30, 14.0), (36, -12.0), (40, -25.0), (42, -26.0), (48, -17.0),
      (54, -8.0), (64, -3.0), (80, 0.0), (100, 0.0)]          # + = bacia para trás
COL = [(0, 0.0), (4, -3.0), (14, -10.0), (17, -12.0), (24, -28.0), (30, -18.0), (36, -15.0), (40, -14.0), (42, -15.0), (48, -10.0),
       (54, -4.0), (64, -1.0), (80, 0.0), (100, 0.0)]        # − = curva para a frente
CAB = [(0, 0.0), (6, -10.0), (14, -20.0), (24, -12.0), (32, 2.0), (40, 22.0), (44, 20.0), (54, 8.0), (64, 2.0), (80, 0.0), (100, 0.0)]
GIRO = [(0, 0.0), (14, 0.0), (22, -12.0), (30, -18.0), (38, -8.0), (48, 0.0), (100, 0.0)]
PE_F = -0.12                                    # tornozelo plantado (final = pé neutro)
PE_LAT = {"Right": [(0, -0.12), (40, -0.12), (60, -LAT_PE), (100, -LAT_PE)], "Left": [(0, 0.12), (40, 0.12), (60, LAT_PE), (100, LAT_PE)]}
W_PE = {"Right": [(0, 1.0), (14, 1.0), (26, 0.0)], "Left": [(0, 1.0), (18, 1.0), (30, 0.0)]}    # 1 = perna deitada; 0 = pé plantado
# mãos no chão: (quadro, frente, lado, ergue) — entre um apoio e outro a mão sobe num arco (não arrasta no chão)
MAO_CHAO = {"Left": [(0, -0.69, 0.36, 0.0), (4, -0.71, 0.35, 0.0), (8, -0.78, 0.31, 0.06), (12, -0.85, 0.27, 0.0), (100, -0.85, 0.27, 0.0)],
            "Right": [(0, -0.69, 0.36, 0.0), (4, -0.71, 0.35, 0.0), (8, -0.78, 0.31, 0.06), (12, -0.85, 0.27, 0.0), (16, -0.85, 0.27, 0.0),
                      (19, -0.78, 0.30, 0.05), (23, -0.68, 0.30, 0.0), (100, -0.68, 0.30, 0.0)]}
W_MAO = {"Left": [(0, 1.0), (15, 1.0), (23, 0.0)], "Right": [(0, 1.0), (29, 1.0), (36, 0.0)]}
W_FR = {"Left": [(0, 0.0), (17, 0.0), (27, 1.0), (48, 1.0), (66, 0.0)], "Right": [(0, 0.0), (32, 0.0), (40, 1.0), (48, 1.0), (66, 0.0)]}
H_MAO = 0.035
MAO_K = globals().get("MAO_K", 0.0)

def mao_chao(l, fr):
    ks = MAO_CHAO[l]
    f = spline([(t, a) for t, a, b, c in ks], fr); la = spline([(t, b) for t, a, b, c in ks], fr); z = suave([(t, c) for t, a, b, c in ks], fr)
    return V(f, la * lado(l), CHAO + H_MAO + max(0.0, z))

# ---------------------------------------------------------------- malha: corpo + rosto
MESH = bpy.data.objects["Default"]; ROSTO = bpy.data.objects.get("unified-face")
GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
def malha():
    dg = bpy.context.evaluated_depsgraph_get()
    me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world
    vs = [W @ v.co for v in me.vertices]; tris = [tuple(p.vertices) for p in me.polygons]
    MESH.evaluated_get(dg).to_mesh_clear()
    fv, fp = [], []
    if ROSTO is not None:
        mr = ROSTO.evaluated_get(dg).to_mesh(); Wr = ROSTO.matrix_world
        fv = [Wr @ v.co for v in mr.vertices]; fp = [tuple(p.vertices) for p in mr.polygons]; ROSTO.evaluated_get(dg).to_mesh_clear()
    return vs, tris, fv, fp
def min_z(vs, fv, partes=None, exceto=()):
    m = 9.0
    for i, v in enumerate(vs):
        d = DONO[i]
        if partes is not None and not d.startswith(partes): continue
        if exceto and d.startswith(exceto): continue
        if v.z < m: m = v.z
    if partes is None:
        for v in fv: m = min(m, v.z)
    return m
PES_M = {l: (l + "Foot", l + "ToeBase") for l in ("Left", "Right")}
MAOS_M = {l: (l + "Hand",) for l in ("Left", "Right")}
EXTREM = PES_M["Left"] + PES_M["Right"] + MAOS_M["Left"] + MAOS_M["Right"]

FOLGA = 0.010
DIRS = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
def penetracao(l):
    vs0, tr0, fv, fp = malha(); jt = P(l + "Arm")
    braco = (l + "Hand", l + "ForeArm", l + "Arm", l + "Shoulder")
    tris = [t for t in tr0 if not any(DONO[i].startswith(braco) or (vs0[i] - jt).length < 0.09 for i in t)]
    base = len(vs0); vs = vs0 + fv; tris += [tuple(base + i for i in t) for t in fp]
    arv = BVHTree.FromPolygons(vs, tris); pior = 0.0
    for i in range(len(DONO)):
        v = vs[i]
        if not DONO[i].startswith((l + "Hand", l + "ForeArm", l + "Arm")): continue
        if DONO[i].startswith(l + "Arm") and (v - jt).length < 0.10: continue
        loc, nrm, idx, dist = arv.find_nearest(v)
        if loc is None: continue
        dentro = (v - loc).dot(nrm) < 0
        if dentro:
            n = 0
            for dd in DIRS:
                h = arv.ray_cast(v + dd * 0.0005, dd, 0.6)
                if h[0] is not None and h[1].dot(dd) > 0: n += 1
            dentro = n >= 5
        pior = max(pior, dist + FOLGA if dentro else FOLGA - dist)
    return pior

def torcao_antebraco(l):
    """giro da mão vai para os ForeArmTwist1/2/3Bind (1/4, 1/2, 3/4) — o antebraço/cotovelo não torce (lei 07/10)"""
    r0 = G.data.bones[l + "ForeArm"].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[l + "Hand"].matrix_local.to_3x3().normalized()
    Rf = Wm(l + "ForeArm").to_3x3().normalized(); qd = (r0.inverted() @ Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
    tw = 2 * math.atan2(qd.y, qd.w)
    if tw > math.pi: tw -= 2 * math.pi
    if tw < -math.pi: tw += 2 * math.pi
    eixo_a = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    for k, f in ((1, 0.25), (2, 0.5), (3, 0.75)):
        b_ = f"{l}ForeArmTwist{k}Bind"
        if b_ in G.pose.bones: G.pose.bones[b_].matrix_basis.identity(); upd(); rotW(b_, Quaternion(eixo_a, tw * f))

A0_TZ = {}
for _l in ("Left", "Right"):
    _ml = {b: G.data.bones[_l + b].head_local for b in ("Leg", "Foot", "ToeBase")}
    A0_TZ[_l] = math.degrees((_ml["Foot"] - _ml["Leg"]).angle(_ml["ToeBase"] - _ml["Foot"]))
def limitar_tornozelo(l, plant_max=28.0, dorsi_max=18.0):
    """lei do pé: gira o pé em volta do tornozelo até ficar ≤ 28° p/ baixo e ≤ 18° p/ cima (medido como a Biomecanica: canela × pé)"""
    s_ = P(l + "Foot") - P(l + "Leg"); f_ = P(l + "ToeBase") - P(l + "Foot")
    plant = A0_TZ[l] - math.degrees(s_.angle(f_)); n_ = s_.cross(f_)
    if n_.length < 1e-6: return
    n_.normalize()
    if plant > plant_max: rotW(l + "Foot", Quaternion(n_, math.radians(plant - plant_max)))
    elif plant < -dorsi_max: rotW(l + "Foot", Quaternion(n_, math.radians(plant + dorsi_max)))

def rm_mao(l, wm, K, wfl):
    """mão apoiada: palma para baixo, dedos entre 'para trás' (K=0) e 'para fora' (K>0); wfl = quanto a palma chapa no chão"""
    fora = fora_de(l); ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    dh = ante - U * ante.dot(U); dh = dh.normalized() if dh.length > 1e-4 else F.copy()
    elev = math.degrees(math.asin(max(-1.0, min(1.0, -ante.dot(U)))))
    fh = fora - U * fora.dot(U); fh.normalize(); dh = (dh + fh * K).normalized()
    a_ = math.radians(max(0.0, elev - 70.0)); dedos = (dh * math.cos(a_) - U * math.sin(a_)).normalized()
    q0 = quadro_mao(l, ante, -fora).to_quaternion()
    return q0.slerp(q0.slerp(quadro_mao(l, dedos, -U).to_quaternion(), wfl), wm).to_matrix()
MAOP = {}
ALVO_FIX = {}      # saída da mão do chão: trajetória contínua (Hermite) — sem soluço

# ---------------------------------------------------------------- pose de um quadro
DZ = {}; SOBE = {}; NOVO = {}; GIRO_COT = {}; MEDIR = False
def pose(fr, braco=True, folga=True):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    giro = spline(GIRO, fr)
    Mh = Wm("Hips"); Mh.translation = O + F * spline(QF, fr) + U * (spline(HZ, fr) + DZ.get(fr, 0.0) - O.z); setW("Hips", Mh)
    rotW("Hips", Quaternion(U, math.radians(giro * 0.4)))
    rotW("Hips", Quaternion(EIXO, math.radians(spline(QP, fr))))
    col = spline(COL, fr)
    for b in ("Spine", "Spine1", "Spine2"):
        rotW(b, Quaternion(U, math.radians(giro * 0.6 / 3)))
        rotW(b, Quaternion(EIXO, math.radians(col / 3)))
    cab = spline(CAB, fr)
    rotW("Neck", Quaternion(U, math.radians(-giro * 0.5)))
    rotW("Neck", Quaternion(EIXO, math.radians(cab * 0.5))); rotW("Head", Quaternion(EIXO, math.radians(cab * 0.5)))
    info = {}
    for l in ("Left", "Right"):
        wp = suave(W_PE[l], fr); fora = fora_de(l)
        k_pe = ss((spline(HZ, fr) - 0.35) / 0.35)
        polo = P(l + "UpLeg") + lerp(U * 0.9 + F * 0.4, F, k_pe).normalized() * 0.6 + fora * (0.12 + 0.30 * (1 - k_pe) * (1 - wp))
        b = V(PE_F + D_BOLA, spline(PE_LAT[l], fr), O.z + 0.014)
        p = 0.0; a_pe = tornozelo_pitch(b, p)
        if wp < 1e-4:
            for _ in range(60):
                ik2(l + "UpLeg", l + "Leg", l + "Foot", a_pe, polo)
                if tz_de(l, p) <= 18.0 or p >= 45: break
                p += 0.5; a_pe = tornozelo_pitch(b, p)
        # perna deitada: tornozelo à frente do quadril, joelho ~15° (relaxado), pés um pouco abertos, calcanhar no chão
        hj = P(l + "UpLeg"); dz = hj.z - (CHAO + 0.075); alc = PERNA * 0.985
        horiz = math.sqrt(max(0.01, alc * alc - dz * dz))
        deitado = V((hj - O).dot(F) + horiz * 0.995, (hj - O).dot(L) + lado(l) * 0.06, CHAO + 0.075)
        a = lerp(a_pe, deitado, wp) + U * SOBE.get((fr, l + "Pe"), 0.0)
        ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        R_pe = (Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]).to_quaternion()
        R_solto = (Quaternion(EIXO, math.radians(-18)).to_matrix() @ Wm(l + "Foot").to_3x3().normalized()).to_quaternion()
        Rf = R_pe.slerp(R_solto, wp).to_matrix()
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        limitar_tornozelo(l)
        if p > 0 and wp < 0.5:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 35) * (1 - 2 * wp))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_real(l)))
    for l in ("Left", "Right"):
        wm = suave(W_MAO[l], fr); wf = suave(W_FR[l], fr)
        fora = fora_de(l); sh = P(l + "Arm")
        solto = sh + (-U + fora * 0.30 + F * 0.08).normalized() * BRACO
        frente = sh + lerp(F - U * 0.10 + fora * 0.45, F - U * 0.35 + fora * 0.05, ss((spline(HZ, fr) - 0.30) / 0.35)).normalized() * BRACO
        alvo = lerp(lerp(solto, frente, wf), mao_chao(l, fr), wm) + U * SOBE.get((fr, l + "Mao"), 0.0)
        if l == "Left": alvo = alvo + (F * 0.18 + U * 0.08) * (4 * wm * (1 - wm))   # (a direita sai para cima/fora: pela frente entrava na coxa)
        else: alvo = alvo + (U * 0.10 + fora * 0.04) * (4 * wm * (1 - wm))
        if (fr, l) in ALVO_FIX: alvo = ALVO_FIX[(fr, l)]         # ao sair do chão a mão vem pela frente (ombro não estica p/ trás)
        polo = sh + lerp(lerp(-F * 0.25 - U * 0.12 + fora * 0.16, -U * 0.35 + fora * 0.15, wf), fora * 0.35 + U * 0.10, wm)
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        K_, wfl_ = MAOP.get((fr, l), (MAO_K, 1.0))
        def mao():
            Rm = rm_mao(l, wm, K_, wfl_)
            Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        mao()
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 25), (2, 35), (3, 20)):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
                pb.rotation_euler = (math.radians(ang * (1 - 0.7 * wm)), 0, 0)
        for k, ang in ((1, 10), (2, 15), (3, 10)):
            pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        upd()
        if not braco: continue
        eixo = (alvo - sh).normalized()
        def com_giro(ang):
            pq = sh + Quaternion(eixo, math.radians(ang * lado(l))) @ (polo - sh)
            ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, pq); mao()
        if MEDIR:
            melhor = (9.0, 0.0)
            for ang in list(range(0, 91, 6)) + list(range(-6, -61, -6)):
                com_giro(ang); dentro = penetracao(l)
                if dentro < melhor[0] - 1e-4: melhor = (dentro, ang)
                if dentro < 0.0015: break
            NOVO[(fr, l)] = melhor[1]; com_giro(melhor[1])
        else:
            com_giro(GIRO_COT.get((fr, l), 0.0))
            if folga: info[l + "M"] = round((penetracao(l) - FOLGA) * -100, 1)
        torcao_antebraco(l)
    return info

def suavizar_max(vals, r=2, passes=2):
    n = len(vals); d = [max(vals[max(0, i - r):i + r + 1]) for i in range(n)]
    for _ in range(passes): d = [sum(d[max(0, i - r):i + r + 1]) / len(d[max(0, i - r):i + r + 1]) for i in range(n)]
    return d
def no_chao(nome, l, fr):
    return (suave(W_PE[l], fr) > 0 and nome.endswith("Pe")) or (suave(W_MAO[l], fr) > 0.999 and mao_chao(l, fr).z < CHAO + H_MAO + 0.002 and nome.endswith("Mao"))

# ---------------------------------------------------------------- 0) orientação da mão apoiada (punho de lado ≤22°, flexão/extensão ≤65°, torção ≤30°)
for _pb in G.pose.bones: _pb.matrix_basis.identity()
upd()
_BIOF = "D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py"
_nsb = {"__name__": "bio", "bpy": bpy}; exec(compile(open(_BIOF, encoding="utf-8").read(), "biomecanica.py", "exec"), _nsb)
BIO = _nsb["Biomecanica"](G)
def _tor(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = Wm(a).to_3x3().normalized(); wb = Wm(b).to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion(); t = math.degrees(2 * math.atan2(q.y, q.w)); return abs((t + 180) % 360 - 180)
GRADE = [(k, w) for k in (-1.0, -0.5, 0.0, 0.5, 1.0, 1.5, 2.0, 3.0) for w in (1.0, 0.85, 0.7)]
for fr in range(N):
    pose(fr, braco=False, folga=False)
    for l in ("Left", "Right"):
        wm = suave(W_MAO[l], fr)
        if wm < 0.01: continue
        melhor = None
        for k, w in GRADE:
            Rm = rm_mao(l, wm, k, w); Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
            setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d())); torcao_antebraco(l)
            m = BIO.medir(); tw = max(_tor(l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), _tor(l + "ForeArmTwist3Bind", l + "Hand"))
            c = 3 * max(0, abs(m[l + "_punho_lat"]) - 18) + max(0, abs(m[l + "_punho"]) - 65) + 3 * max(0, tw - 26) + (1 - w) * 4
            if melhor is None or c < melhor[0]: melhor = (c, k, w)
        MAOP[(fr, l)] = (melhor[1], melhor[2])
for l in ("Left", "Right"):
    fs = [f for f in range(N) if (f, l) in MAOP]
    for idx in range(2):
        v = [MAOP[(f, l)][idx] for f in fs]
        for _ in range(3): v = [sum(v[max(0, i - 3):i + 4]) / len(v[max(0, i - 3):i + 4]) for i in range(len(v))]
        for f, x in zip(fs, v): MAOP[(f, l)] = (x, MAOP[(f, l)][1]) if idx == 0 else (MAOP[(f, l)][0], x)
# conserto local: quadro que ainda passa do limite com o valor suavizado pega a orientação mais próxima que cumpre
def _aval(l, wm, k, w):
    Rm = rm_mao(l, wm, k, w); Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
    setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d())); torcao_antebraco(l)
    m = BIO.medir(); tw = max(_tor(l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), _tor(l + "ForeArmTwist3Bind", l + "Hand"))
    return max(0, abs(m[l + "_punho_lat"]) - 26) + max(0, abs(m[l + "_punho"]) - 72) + max(0, tw - 32)
CONSERTO = []
for (fr, l), (k0, w0) in sorted(MAOP.items()):
    wm = suave(W_MAO[l], fr)
    pose(fr, braco=False, folga=False)
    if _aval(l, wm, k0, w0) <= 0: continue
    melhor = None
    for dk in [x * 0.125 for x in range(-12, 13)]:
        for w in (1.0, 0.9, 0.8, 0.7, 0.6, 0.5):
            pen = _aval(l, wm, k0 + dk, w); c = pen * 100 + abs(dk) + 3 * abs(w - w0)
            if melhor is None or c < melhor[0]: melhor = (c, k0 + dk, w, pen)
    MAOP[(fr, l)] = (melhor[1], melhor[2]); CONSERTO.append((fr, l[0], round(melhor[1], 2), melhor[2], round(melhor[3], 1)))
print("conserto da mão (quadro, lado, K, chapada, excesso):", CONSERTO)
for l in ("Left", "Right"):
    fs = [f for f in range(N) if (f, l) in MAOP]
    print(l, "mão apoiada (K, chapada):", [(f, round(MAOP[(f, l)][0], 2), round(MAOP[(f, l)][1], 2)) for f in fs[::3]])

# ---------------------------------------------------------------- 1) contato com o chão pela malha
for volta in range(3):
    need = []
    for fr in range(N):
        pose(fr, braco=False)
        vs, _, fv, _ = malha()
        mz = min_z(vs, fv, exceto=EXTREM)
        d = CHAO - mz
        if fr >= SAI: d = max(d, 0.0)
        need.append(DZ.get(fr, 0.0) + d)
        for l in ("Left", "Right"):
            for nome, partes in ((l + "Pe", PES_M[l]), (l + "Mao", MAOS_M[l])):
                dm = CHAO - min_z(vs, fv, partes=partes)
                if dm > 0 or no_chao(nome, l, fr): SOBE[(fr, nome)] = SOBE.get((fr, nome), 0.0) + dm
    if volta < 2:
        for fr in range(N): DZ[fr] = need[fr]
    else:
        no = need[:SAI]; no = [(no[max(0, i - 1)] + no[i] + no[min(len(no) - 1, i + 1)]) / 3 for i in range(len(no))]
        fora_ch = suavizar_max([need[fr] for fr in range(SAI, N)])
        fora_ch = [max(v, no[-1] * max(0.0, 1 - (i + 1) / 8)) for i, v in enumerate(fora_ch)]
        for fr in range(N): DZ[fr] = no[fr] if fr < SAI else fora_ch[fr - SAI]
print("correção do quadril (cm):", [round(DZ[f] * 100, 1) for f in range(0, N, 4)])
for l in ("Left", "Right"):
    for nome in (l + "Pe", l + "Mao"):
        sv = [SOBE.get((f, nome), 0.0) for f in range(N)]
        sv = [(sv[max(0, i - 1)] + sv[i] + sv[min(N - 1, i + 1)]) / 3 for i in range(N)]
        for f in range(N): SOBE[(f, nome)] = sv[f]

# ---------------------------------------------------------------- 2) corpo sólido: giro do cotovelo
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
MEDIR = True
for fr in range(N): pose(fr)
for l in ("Left", "Right"):
    bruto = [NOVO.get((i, l), 0.0) for i in range(N)]
    dil = [max(bruto[max(0, i - 2):i + 3], key=abs) for i in range(N)]
    for _ in range(2): dil = [sum(dil[max(0, i - 2):i + 3]) / len(dil[max(0, i - 2):i + 3]) for i in range(N)]
    for i in range(N): GIRO_COT[(i, l)] = dil[i]
    print(l, "giro do cotovelo (graus):", [round(x) for x in dil[::4]])
MEDIR = False

def extremidades(so_sobe):
    for fr in range(N):
        pose(fr, folga=False); vs, _, fv, _ = malha()
        for l in ("Left", "Right"):
            for nome, partes in ((l + "Pe", PES_M[l]), (l + "Mao", MAOS_M[l])):
                dm = CHAO - min_z(vs, fv, partes=partes)
                if dm > 0 or (no_chao(nome, l, fr) and not so_sobe): SOBE[(fr, nome)] = SOBE.get((fr, nome), 0.0) + dm
for _ in range(2): extremidades(False)
for l in ("Left", "Right"):
    for nome in (l + "Pe", l + "Mao"):
        sv = [SOBE.get((f, nome), 0.0) for f in range(N)]
        sv = [max(sv[max(0, i - 1):i + 2]) for i in range(N)]
        sv = [(sv[max(0, i - 1)] + sv[i] + sv[min(N - 1, i + 1)]) / 3 for i in range(N)]
        for f in range(N): SOBE[(f, nome)] = sv[f]
# ao descolar do chão a correção da mão sai em rampa (antes trocava de regime num quadro só = soluço no movimento)
for l in ("Left", "Right"):
    nome = l + "Mao"; cs = [f for f in range(N) if no_chao(nome, l, f)]
    if not cs: continue
    c = max(cs)
    for f in range(c + 1, min(N, c + 7)):
        SOBE[(f, nome)] = lerp(SOBE.get((c, nome), 0.0), SOBE.get((f, nome), 0.0), ss((f - c) / 6))
for _ in range(4): extremidades(True)

for l in ("Right",):
    cs = [f for f in range(N) if no_chao(l + "Mao", l, f)]; c = max(cs); e = c + 8
    pos = {}
    for f in (c - 1, c, e, e + 1):
        pose(f, folga=False); pos[f] = P(l + "Hand").copy()
    m0 = pos[c] - pos[c - 1]; m1 = pos[e + 1] - pos[e]; h = e - c
    for f in range(c + 1, e):
        x = (f - c) / h
        ALVO_FIX[(f, l)] = pos[c] * (2 * x ** 3 - 3 * x ** 2 + 1) + m0 * h * (x ** 3 - 2 * x ** 2 + x) + pos[e] * (-2 * x ** 3 + 3 * x ** 2) + m1 * h * (x ** 3 - x ** 2)
    print(l, "saída da mão em Hermite q", c, "->", e)

# ---------------------------------------------------------------- 3) grava (inclui os ossos de torção do antebraço)
LOG = []
for fr in range(N):
    info = pose(fr)
    vs, _, fv, _ = malha()
    chao_cm = round((min_z(vs, fv) - CHAO) * 100, 1)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    if fr % 4 == 0 or fr in (26, 30, 42, 54):
        LOG.append(f"{fr:3d} E {info['Left']} D {info['Right']} folga mãoE {info['LeftM']} cm  mãoD {info['RightM']} cm  ponto_mais_baixo {chao_cm} cm")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros"); print("\n".join(LOG))
