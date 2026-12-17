# Biblioteca do corpo para as animações dos MORADORES (16/10/2026) — extraída do levantar_de_brucos (v7h, conferido em todas as leis).
# Uso no gerador: exec(compile(open(LIB).read(), LIB, 'exec'), globals()) — define G, P, Wm, setW, rotW, ik2, upd, O, F, L, U, EIXO,
# spline/suave/vspl, pé (tz_de, plantar, por_tornozelo, alinhar_pe, limitar_tornozelo, dedos_pe), malha/min_z/penetracao,
# torcao_antebraco, misturar_fim e a pose de pé APROVADA (FIMB, X_PE, LAT_FIM, X_FIM, HZ_FIM).
# LEI do pé: no GTA o tornozelo vai a 36-43° p/ cima — aqui ≤ 18° (o calcanhar sobe / pé apoia na ponta só até o limite).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
DIRB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/"
FONTE = DIRB + "base_subir_escada_aprovada_fonte.py"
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
def V(f, lat, z): return O + F * f + L * lat + U * (z - O.z)
def VV(t): return V(t[0], t[1], t[2])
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
def vspl(knots, t): return spline([(a, Vector(b)) for a, b in knots], t)

# ---------------------------------------------------------------- pose final = pose de pé APROVADA (reacao_levantar_APROVADA q59)
ad = G.animation_data
ad.action = bpy.data.actions["reacao_levantar_APROVADA"]; sc.frame_set(59); upd()
FIMB = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
X_PE = (P("LeftFoot") - O).dot(F); LAT_FIM = abs((P("LeftFoot") - O).dot(L)); X_FIM = (P("Hips") - O).dot(F); HZ_FIM = P("Hips").z - O.z
ad.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()

def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0
A0_TZ = {}
for _l in ("Left", "Right"):
    _ml = {b: G.data.bones[_l + b].head_local for b in ("Leg", "Foot", "ToeBase")}
    A0_TZ[_l] = math.degrees((_ml["Foot"] - _ml["Leg"]).angle(_ml["ToeBase"] - _ml["Foot"]))
def plantar(l):
    s_ = P(l + "Foot") - P(l + "Leg"); f_ = P(l + "ToeBase") - P(l + "Foot")
    return A0_TZ[l] - math.degrees(s_.angle(f_)), s_.cross(f_)
def por_tornozelo(l, alvo):
    """gira o pé SÓ na dobradiça do tornozelo (plano canela×pé) até a flexão plantar = alvo (− = ponta p/ cima)"""
    pl, n_ = plantar(l)
    if n_.length < 1e-6: return
    rotW(l + "Foot", Quaternion(n_.normalized(), math.radians(pl - alvo)))
def alinhar_pe(l):
    """pé livre: a ponta fica no plano quadril–joelho–tornozelo, do lado da frente da canela (sem torcer o joelho)"""
    t = (P(l + "Leg") - P(l + "UpLeg")).normalized(); s_ = (P(l + "Foot") - P(l + "Leg")).normalized()
    n = t.cross(s_)
    if n.length < 0.05: return
    n.normalize(); f = P(l + "ToeBase") - P(l + "Foot"); fd = f - n * f.dot(n)
    a = f - s_ * f.dot(s_); b = fd - s_ * fd.dot(s_)
    if a.length < 1e-5 or b.length < 1e-5: return
    rotW(l + "Foot", a.rotation_difference(b))
def limitar_tornozelo(l, plant_max=30.0, dorsi_max=18.0):
    pl, n_ = plantar(l)
    if n_.length < 1e-6: return
    n_.normalize()
    if pl > plant_max: rotW(l + "Foot", Quaternion(n_, math.radians(pl - plant_max)))
    elif pl < -dorsi_max: rotW(l + "Foot", Quaternion(n_, math.radians(pl + dorsi_max)))
def dedos_pe(l, ang):
    """dobra os dedos do pé p/ cima (para a canela) na articulação da bola, ≤ 35°"""
    if ang <= 0.5: return
    _, n_ = plantar(l)
    if n_.length < 1e-6: return
    Mt = Wm(l + "ToeBase"); Rt = Quaternion(n_.normalized(), math.radians(min(ang, 35.0))).to_matrix() @ Mt.to_3x3().normalized()
    Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))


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
def joelho_z(vs, l):
    jk = P(l + "Leg"); m = 9.0
    for i, v in enumerate(vs):
        if DONO[i].startswith((l + "Leg", l + "UpLeg")) and (v - jk).length < 0.075 and v.z < m: m = v.z
    return m
COXA = (G.data.bones["LeftLeg"].head_local - G.data.bones["LeftUpLeg"].head_local).length
CANELA = (G.data.bones["LeftFoot"].head_local - G.data.bones["LeftLeg"].head_local).length
PERNAS = ("LeftUpLeg", "LeftLeg", "RightUpLeg", "RightLeg")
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
        if not DONO[i].startswith(l + "Hand"): pior = max(pior, CHAO + 0.002 - v.z)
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

def rm_mao(l, wm, K, wfl):
    """mão apoiada: palma para baixo, dedos na direção do antebraço (K>0 abre p/ fora); wfl = quanto a palma chapa no chão"""
    fora = fora_de(l); ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    dh = ante - U * ante.dot(U); dh = dh.normalized() if dh.length > 1e-4 else F.copy()
    elev = math.degrees(math.asin(max(-1.0, min(1.0, -ante.dot(U)))))
    fh = fora - U * fora.dot(U); fh.normalize(); dh = (dh + fh * K).normalized()
    a_ = math.radians(max(0.0, elev - 70.0)); dedos = (dh * math.cos(a_) - U * math.sin(a_)).normalized()
    q0 = quadro_mao(l, ante, -fora).to_quaternion()
    return q0.slerp(q0.slerp(quadro_mao(l, dedos, -U).to_quaternion(), wfl), wm).to_matrix()
MAOP = {}

def misturar_fim(w):
    if w <= 0: return
    for pb in G.pose.bones:
        A = pb.matrix_basis; B = FIMB[pb.name]
        la, ra, sa = A.decompose(); lb, rb, sb = B.decompose()
        pb.matrix_basis = Matrix.LocRotScale(la.lerp(lb, w), ra.slerp(rb, w), sa.lerp(sb, w))
    upd()
