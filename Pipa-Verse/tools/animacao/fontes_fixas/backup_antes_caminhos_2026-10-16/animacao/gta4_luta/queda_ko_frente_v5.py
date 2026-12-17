# QUEDA DO JOGADOR NO NOCAUTE, DE FRENTE / DE BRUÇOS (16/10/2026, fila GTA IV item 2) — referência: dam_ko.wad / ko_back (39 q, 30 fps).
# NÃO copia curvas: nossas chaves com o tempo, as fases e as poses-chave da ficha (referencia/gta4_anim/luta.json):
#   q0 de pé neutro | q0-4 golpe por trás: cabeça chicoteia p/ frente, tronco enrola | q3-7 passo do pé direito p/ frente
#   q8-18 joelhos cedem e batem no chão (pelve 0,36 m em q18, dedos do pé dobrados) | q14-22 mãos vão à frente e aparam no chão
#   q18-24 o tronco tomba p/ a frente (GTA: tronco 41° -> 106°) | q24-38 acomoda de bruços: rosto virado p/ o lado (não fica no chão),
#   braço direito ao lado da cabeça, esquerdo ao lado do peito, joelhos meio dobrados (GTA ~50°), pés soltos no ar
#   Avanço do corpo ~0,95 m (GTA 1,33). O giro do ragdoll do GTA (−71°) NÃO foi copiado (só −8°).
# Máquina = a do levantar_de_costas / queda_ko_costas (splines no tempo + IK + contato na malha + mão chapada sem torção).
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
NOME = globals().get("NOME_ACAO", "queda_ko_frente")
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
N = 39
TOCA = 18                                       # os joelhos batem no chão (GTA q18: pelve 0,358)
SAI = 10 ** 6
QUEDA = True
LAT_PE = 0.085; HZ0 = 0.725; BRACO = 0.385
QF = [(0, 0.0), (3, 0.04), (8, 0.22), (14, 0.42), (18, 0.52), (21, 0.70), (24, 0.86), (30, 0.93), (38, 0.95)]
HZ = [(0, HZ0), (4, 0.70), (10, 0.61), (14, 0.52), (18, 0.42), (20, 0.30), (22, 0.20), (25, 0.15), (30, 0.13), (38, 0.13)]
QP = [(0, 0.0), (4, -10.0), (10, -15.0), (16, -22.0), (18, -38.0), (20, -58.0), (22, -74.0), (25, -85.0), (30, -88.0), (38, -88.0)]   # − = bacia p/ frente
COL = [(0, 0.0), (3, -15.0), (10, -12.0), (18, -18.0), (22, -10.0), (28, 0.0), (38, 4.0)]
CAB = [(0, 0.0), (2, -25.0), (8, -10.0), (18, 10.0), (22, 24.0), (28, 20.0), (38, 16.0)]           # + = cabeça p/ trás (protege o rosto)
GIRAR_CAB = [(0, 0.0), (20, 0.0), (28, 55.0), (38, 60.0)]                                            # rosto vira p/ o lado direito
GIRO = [(0, 0.0), (10, -6.0), (20, -8.0), (30, -5.0), (38, -5.0)]
PE_FS = {"Right": [(0, 0.0), (3, 0.0), (7, 0.30), (38, 0.30)], "Left": [(0, 0.0), (38, 0.0)]}
PE_Z = {"Right": [(0, 0.0), (3, 0.0), (5, 0.06), (7, 0.0), (38, 0.0)], "Left": [(0, 0.0), (38, 0.0)]}
PE_LAT = {"Right": [(0, -LAT_PE), (38, -LAT_PE)], "Left": [(0, LAT_PE), (38, LAT_PE)]}
W_PE = {"Right": [(0, 0.0), (9, 0.0), (18, 1.0)], "Left": [(0, 0.0), (11, 0.0), (19, 1.0)]}     # 0 = plantado; 1 = joelho no chão / deitado
# tornozelo atrás do quadril: (quadro, recuo, altura absoluta, lado) — ajoelhado (canela no chão, dedos dobrados) -> de bruços (joelho meio dobrado, pé no ar)
# tornozelo: (quadro, recuo atrás do quadril, altura absoluta, lado absoluto). Geometria: quadril de bruços a ~0,12 m, coxa 0,40, canela 0,38
#   ajoelhado (q18-21): joelho no chão sob o quadril, canela deitada atrás (tornozelo 0,44 atrás, a 0,10 m)
#   de bruços: esquerda com o joelho no chão 0,40 atrás e a canela subindo 35°; direita puxada p/ o lado (joelho no chão ao lado)
DEIT = {"Right": [(18, 0.52, 0.09, -0.12), (21, 0.52, 0.09, -0.14), (26, 0.55, 0.18, -0.30), (32, 0.60, 0.22, -0.39), (38, 0.60, 0.22, -0.39)],
        "Left": [(19, 0.52, 0.09, 0.12), (22, 0.52, 0.09, 0.13), (27, 0.66, 0.24, 0.14), (32, 0.71, 0.29, 0.14), (38, 0.71, 0.29, 0.14)]}
JOELHO_BRUCOS = {"Right": (-0.27, 0.30), "Left": (-0.40, 0.03)}   # (frente, fora) do joelho em relação ao quadril, de bruços
PE_CHAO_ATE = {"Right": 21, "Left": 22}                            # dedos dobrados no chão enquanto ajoelhado; depois o pé fica no ar
TH_FIM = [(18, 0.0), (24, 10.0), (30, 22.0), (38, 22.0)]           # pé: dedos dobrados (neutro) -> solto (22° p/ baixo)
MAO_CHAO = {"Left": [(0, 1.25, 0.25, 0.0), (26, 1.25, 0.26, 0.0), (29, 1.18, 0.38, 0.04), (33, 1.02, 0.36, 0.03), (36, 0.95, 0.30, 0.0), (38, 0.95, 0.30, 0.0)],
            "Right": [(0, 1.45, 0.28, 0.0), (27, 1.47, 0.29, 0.0), (30, 1.56, 0.33, 0.04), (34, 1.66, 0.36, 0.02), (36, 1.68, 0.36, 0.0), (38, 1.68, 0.36, 0.0)]}
W_MAO = {"Left": [(0, 0.0), (16, 0.0), (23, 1.0)], "Right": [(0, 0.0), (17, 0.0), (24, 1.0)]}
W_FR = {"Left": [(0, 0.0), (12, 1.0), (38, 1.0)], "Right": [(0, 0.0), (14, 1.0), (38, 1.0)]}
W_AB = {"Left": [(0, 0.0), (38, 0.0)], "Right": [(0, 0.0), (38, 0.0)]}
W_JOG = {"Left": [(0, 0.0), (38, 0.0)], "Right": [(0, 0.0), (38, 0.0)]}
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

def pdef_de(l):
    G.pose.bones[l + "Hand"].matrix_basis.identity(); upd()
    return (Wm(l + "Hand").to_3x3().normalized() @ g["PALMA"][l]).normalized()
def rm_mao(l, wm, K, wfl, pdef=None):
    """mão apoiada: palma para baixo, dedos entre 'para trás' (K=0) e 'para fora' (K>0); wfl = quanto a palma chapa no chão"""
    fora = fora_de(l); ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    dh = ante - U * ante.dot(U); dh = dh.normalized() if dh.length > 1e-4 else F.copy()
    elev = math.degrees(math.asin(max(-1.0, min(1.0, -ante.dot(U)))))
    fh = fora - U * fora.dot(U); fh.normalize(); dh = (dh + fh * K).normalized()
    a_ = math.radians(max(0.0, elev - 70.0)); dedos = (dh * math.cos(a_) - U * math.sin(a_)).normalized()
    q0 = quadro_mao(l, ante, -fora if pdef is None else pdef).to_quaternion()
    return q0.slerp(q0.slerp(quadro_mao(l, dedos, -U).to_quaternion(), wfl), wm).to_matrix()
MAOP = {}
ALVO_FIX = {}      # saída da mão do chão: trajetória contínua (Hermite) — sem soluço

# pé construído pela canela: dobradiça do tornozelo, rotação de repouso canela->pé e o sinal da flexão plantar
HINGE = {}; RREL = {}; SGN = {}
for _l in ("Left", "Right"):
    _bl, _bf, _bt = (G.data.bones[_l + n] for n in ("Leg", "Foot", "ToeBase"))
    _cn = (_bf.head_local - _bl.head_local).normalized(); _fw = (_bt.head_local - _bf.head_local); _fw.z = 0; _fw.normalize()
    HINGE[_l] = _bl.matrix_local.to_3x3().normalized().inverted() @ _cn.cross(_fw).normalized()
    RREL[_l] = _bl.matrix_local.to_3x3().normalized().inverted() @ _bf.matrix_local.to_3x3().normalized()
_PEL = {_l: G.data.bones[_l + "Foot"].matrix_local.to_3x3().normalized().inverted() @ (G.data.bones[_l + "ToeBase"].head_local - G.data.bones[_l + "Foot"].head_local).normalized() for _l in ("Left", "Right")}
def plantar_de(l, Rfoot):
    s_ = (P(l + "Foot") - P(l + "Leg")).normalized(); fw = (Rfoot @ _PEL[l]).normalized()                     # Rfoot = orientação do pé NO MUNDO
    return A0_TZ[l] - math.degrees(s_.angle(fw))
for _l in ("Left", "Right"):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); _Wl = Wm(_l + "Leg").to_3x3().normalized(); _h = (_Wl @ HINGE[_l]).normalized()
    _R = Quaternion(_h, math.radians(10)).to_matrix() @ _Wl @ RREL[_l]
    SGN[_l] = 1.0 if plantar_de(_l, _R) > 0 else -1.0
print("sinal da flexão plantar:", SGN)

def alinhar_pe(l, w):
    """gira o pé em volta da canela até a ponta ficar no plano quadril–joelho–tornozelo (o osso da canela do IK pode vir torcido)"""
    h, k, a = P(l + "UpLeg"), P(l + "Leg"), P(l + "Foot")
    t_, s_ = (k - h).normalized(), (a - k).normalized()
    if math.degrees(t_.angle(s_)) < 12: return
    n = t_.cross(s_).normalized(); f = P(l + "ToeBase") - a; fp = f - s_ * f.dot(s_)
    if fp.length < 1e-6: return
    fp.normalize(); alvo = s_.cross(n).normalized()
    if alvo.dot(fp) < 0: alvo = -alvo
    ang = math.atan2(fp.cross(alvo).dot(s_), fp.dot(alvo)) * min(1.0, w * 3)
    rotW(l + "Foot", Quaternion(s_, ang))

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
    gc = spline(GIRAR_CAB, fr)
    if abs(gc) > 0.01:
        ax = (P("Head") - P("Neck")).normalized(); rotW("Neck", Quaternion(ax, math.radians(-gc * 0.45))); rotW("Head", Quaternion(ax, math.radians(-gc * 0.55)))
    info = {}
    for l in ("Left", "Right"):
        wp = suave(W_PE[l], fr); fora = fora_de(l)
        k_pe = ss((spline(HZ, fr) - 0.35) / 0.35)
        polo = P(l + "UpLeg") + lerp(U * 0.9 + F * 0.4, F, k_pe).normalized() * 0.6 + fora * (0.12 + 0.30 * (1 - k_pe) * (1 - wp))
        b = V(spline(PE_FS[l], fr) + D_BOLA, spline(PE_LAT[l], fr), O.z + 0.014 + spline(PE_Z[l], fr))
        p = 0.0; a_pe = tornozelo_pitch(b, p)
        if wp < 0.999:                                   # (antes só com o pé 100% plantado: o calcanhar caía de uma vez ao soltar)
            for _ in range(60):
                ik2(l + "UpLeg", l + "Leg", l + "Foot", a_pe, polo)
                if tz_de(l, p) <= 18.0 or p >= 45: break
                p += 0.5; a_pe = tornozelo_pitch(b, p)
        # perna deitada: tornozelo à frente do quadril, joelho ~15° (relaxado), pés um pouco abertos, calcanhar no chão
        hj = P(l + "UpLeg"); ks = DEIT[l]
        rec = spline([(t, x) for t, x, z, la in ks], fr); zz = spline([(t, z) for t, x, z, la in ks], fr); la_ = spline([(t, la) for t, x, z, la in ks], fr)
        deitado = V((hj - O).dot(F) - rec, la_, CHAO + zz)                       # atrás do quadril (de bruços)
        pr = ss((fr - 18) / 8)
        kf, ko = JOELHO_BRUCOS[l]
        polo_aj = hj + F * 0.35 - U * 0.50 + fora * 0.18                       # ajoelhado: joelho p/ baixo e à frente
        polo_br = hj + (F * kf + fora * ko - U * 0.08) * 1.5                    # de bruços: na direção de onde o joelho deita
        polo = polo.lerp(polo_aj.lerp(polo_br, pr), wp)
        a = lerp(a_pe, deitado, wp) + U * SOBE.get((fr, l + "Pe"), 0.0)
        ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        R_pe = (Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]).to_quaternion()
        R_solto = (Quaternion(EIXO, math.radians(-18)).to_matrix() @ Wm(l + "Foot").to_3x3().normalized()).to_quaternion()
        if wp < 1e-4: Rf = R_pe.to_matrix()
        else:                                                       # pé soltando: construído a partir da CANELA, só na dobradiça (não vira)
            Wl_ = Wm(l + "Leg").to_3x3().normalized(); hinge = (Wl_ @ HINGE[l]).normalized()
            th_pe = max(-16.0, min(26.0, plantar_de(l, R_pe.to_matrix())))
            th = th_pe + (spline(TH_FIM, fr) - th_pe) * ss(wp)
            R_th = Quaternion(hinge, math.radians(SGN[l] * th)).to_matrix() @ Wl_ @ RREL[l]
            Rf = R_pe.to_matrix().to_quaternion().slerp(R_th.to_quaternion(), min(1.0, wp * 5)).to_matrix()
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if wp > 1e-4: alinhar_pe(l, wp)
        limitar_tornozelo(l)
        if p > 0 and wp < 0.5:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 35) * (1 - 2 * wp))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_real(l)))
    for l in ("Left", "Right"):
        wm = suave(W_MAO[l], fr); wf = suave(W_FR[l], fr)
        fora = fora_de(l); sh = P(l + "Arm")
        up_c = (P("Neck") - P("Spine2")).normalized(); fw_c = up_c.cross(P("RightArm") - P("LeftArm")).normalized()
        fo_c = (fora - up_c * fora.dot(up_c) - fw_c * fora.dot(fw_c)).normalized()
        solto = sh + (-up_c + fo_c * 0.30 + fw_c * 0.08).normalized() * BRACO              # solto no referencial do PEITO
        frente = sh + (F * 0.90 - U * 0.40 + fora * 0.25).normalized() * BRACO        # mãos à frente p/ aparar (direção fixa: sem tranco)
        jogado = sh + (fo_c * 0.85 + fw_c * 0.22 + up_c * 0.05).normalized() * BRACO * 0.97   # golpe: braços abertos p/ fora e à frente do PEITO
        aberto = sh + (fo_c * 0.75 - up_c * 0.55 + fw_c * 0.10).normalized() * BRACO * 0.97
        alvo = lerp(lerp(lerp(lerp(solto, frente, wf), aberto, suave(W_AB[l], fr)), jogado, suave(W_JOG[l], fr)), mao_chao(l, fr), wm) + U * SOBE.get((fr, l + "Mao"), 0.0)
        if l == "Left": alvo = alvo + (F * 0.18 + U * 0.08) * (4 * wm * (1 - wm))   # (a direita sai para cima/fora: pela frente entrava na coxa)
        else: alvo = alvo + (U * 0.10 + fora * 0.04) * (4 * wm * (1 - wm))
        if (fr, l) in ALVO_FIX: alvo = ALVO_FIX[(fr, l)]         # ao sair do chão a mão vem pela frente (ombro não estica p/ trás)
        polo = sh + lerp(lerp(-F * 0.25 - U * 0.12 + fora * 0.16, -U * 0.35 + fora * 0.15, wf), fora * 0.55 + (F * 0.10 - U * 0.05 if l == "Right" else -F * 0.05 - U * 0.20), wm)   # de bruços: cotovelo p/ o lado, no chão
        wj = suave(W_JOG[l], fr)
        polo = polo.lerp(sh - up_c * 0.40 + fo_c * 0.25 + fw_c * 0.05, (1.0 - wm) * suave(W_JOG[l][:2], fr))   # cotovelo p/ baixo desde o início; cede ao polo do chão quando a mão desce   # cotovelo p/ baixo (peito), não p/ trás
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        K_, wfl_ = MAOP.get((fr, l), (MAO_K, 1.0))
        PDEF = (Wm(l + "Hand").to_3x3().normalized() @ g["PALMA"][l]).normalized()      # palma herdada do antebraço = torção zero
        def mao():
            Rm = rm_mao(l, wm, K_, wfl_, PDEF)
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
    return (suave(W_PE[l], fr) > 0 and nome.endswith("Pe") and fr <= PE_CHAO_ATE[l]) or (suave(W_MAO[l], fr) > 0.999 and mao_chao(l, fr).z < CHAO + H_MAO + 0.002 and nome.endswith("Mao"))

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
            Rm = rm_mao(l, wm, k, w, pdef_de(l)); Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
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
    Rm = rm_mao(l, wm, k, w, pdef_de(l)); Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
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
        if fr < TOCA: d = max(d, 0.0)                    # no ar só não pode entrar no chão; depois de bater, encosta
        need.append(DZ.get(fr, 0.0) + d)
        for l in ("Left", "Right"):
            for nome, partes in ((l + "Pe", PES_M[l]), (l + "Mao", MAOS_M[l])):
                dm = CHAO - min_z(vs, fv, partes=partes)
                if dm > 0 or no_chao(nome, l, fr): SOBE[(fr, nome)] = SOBE.get((fr, nome), 0.0) + dm
    if volta < 2:
        for fr in range(N): DZ[fr] = need[fr]
    else:
        ar = suavizar_max(need[:TOCA]); ch = need[TOCA:]
        ch = [max((ch[max(0, i - 1)] + ch[i] + ch[min(len(ch) - 1, i + 1)]) / 3, ch[i] - 0.001) for i in range(len(ch))]   # média, sem afundar >1 mm
        ar = [max(v, ch[0] * max(0.0, 1 - (TOCA - i) / 6)) if ch[0] > 0 else v for i, v in enumerate(ar)]
        for fr in range(N): DZ[fr] = ar[fr] if fr < TOCA else ch[fr - TOCA]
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

for l in ():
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
    if fr % 4 == 0 or fr in (2, 18, 21, 38):
        LOG.append(f"{fr:3d} E {info['Left']} D {info['Right']} folga mãoE {info['LeftM']} cm  mãoD {info['RightM']} cm  ponto_mais_baixo {chao_cm} cm")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros"); print("\n".join(LOG))
