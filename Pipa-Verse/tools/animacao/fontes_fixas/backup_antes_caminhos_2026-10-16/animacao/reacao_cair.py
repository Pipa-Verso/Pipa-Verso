# Reação "cair" do NPC (05/10/2026, tarefa 5): no 3º golpe ele cai de costas. Começa como o cambalear aprovado
# (cabeça para trás, passo do pé direito para trás), os joelhos cedem, as mãos vão para trás amortecer, senta e
# rola de costas com o queixo encolhido (a cabeça não bate), termina deitado de costas, joelhos meio dobrados.
# Contato com o chão MEDIDO NA MALHA em todos os quadros: nada abaixo do chão; do quadro em que a bunda toca em
# diante, o corpo encosta no chão (quadril desce até o ponto mais baixo da malha tocar). Corpo sólido: cotovelo gira
# até o braço não entrar no corpo. Mesmo esqueleto Genies dos NPCs. Gera a ação "reacao_cair".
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
CHAO = O.z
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
    """ângulo real do tornozelo (pé em relação à canela, 0 = repouso; + = ponta para cima)"""
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = (P(l + "ToeBase") - P(l + "Foot")); pe = pe - EIXO * pe.dot(EIXO); pe.normalize()
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - TZ0
for pb in G.pose.bones: pb.matrix_basis.identity()
upd(); TZ0 = 0.0; TZ0 = tz_real("Left")                  # repouso = 0

# ---------------------------------------------------------------- roteiro (30 fps)
N = 46
TOCA = 22                                       # a bunda toca o chão
LAT_PE = 0.085; HZ0 = 0.725; BRACO = 0.385
# quadril: frente (m), altura planejada (corrigida pela malha), inclinação para trás (graus)
QF = [(0, 0.0), (3, -0.04), (9, -0.15), (14, -0.25), (18, -0.36), (22, -0.45), (30, -0.52), (45, -0.55)]
HZ = [(0, HZ0), (6, HZ0 - 0.035), (12, 0.62), (16, 0.45), (20, 0.24), (22, 0.13), (30, 0.11), (45, 0.10)]
QP = [(0, 0.0), (4, 6.0), (12, 14.0), (18, 25.0), (22, 38.0), (27, 55.0), (32, 74.0), (38, 85.0), (45, 87.0)]
COL = [(0, 0.0), (4, 8.0), (10, 2.0), (16, -6.0), (22, -15.0), (28, -12.0), (36, -3.0), (45, 0.0)]   # coluna: + = para trás
CAB = [(0, 0.0), (2, 20.0), (6, 8.0), (12, -6.0), (18, -16.0), (24, -24.0), (32, -20.0), (40, -7.0), (45, -5.0)]  # queixo: - = encolhido
GIRO = [(0, 0.0), (3, 8.0), (10, 5.0), (22, 3.0), (45, 0.0)]
# pés: em pé (bola no chão / passo) → no chão de calcanhar (pernas para a frente)
PES = {
    "Right": dict(f=[(0, 0.0), (3, 0.0), (9, -0.25), (45, -0.25)], lat=[(0, -LAT_PE), (9, -LAT_PE - 0.02), (45, -LAT_PE - 0.02)],
                  z=[(0, 0.0), (3, 0.0), (5, 0.06), (8, 0.02), (9, 0.0), (45, 0.0)],
                  p=[(0, 0.0), (2, 10.0), (4, 25.0), (7, 15.0), (9, 12.0), (12, 28.0), (16, 30.0), (45, 30.0)],
                  chao=[(14, V(-0.14, -0.10, 0.075)), (22, V(-0.12, -0.10, 0.075)), (28, V(-0.04, -0.11, 0.17)), (34, V(0.0, -0.12, 0.13)), (45, V(0.02, -0.13, 0.075))]),
    "Left": dict(f=[(0, 0.0), (45, 0.0)], lat=[(0, LAT_PE), (45, LAT_PE)], z=[(0, 0.0), (45, 0.0)],
                 p=[(0, 0.0), (45, 0.0)],
                 chao=[(14, V(-0.02, 0.10, 0.075)), (22, V(0.02, 0.10, 0.075)), (28, V(0.06, 0.11, 0.14)), (34, V(0.07, 0.11, 0.11)), (45, V(0.06, 0.12, 0.075))]),
}
W_PE = [(0, 0.0), (12, 0.0), (21, 1.0)]          # 0 = pé em pé; 1 = pé no chão de calcanhar (relaxado)
# mãos: soltas → jogadas pelo susto → para trás amortecer no chão → deitadas ao lado do corpo
BAL = [(0, 0.0), (3, 1.0), (10, 0.0)]
W_MAO = [(0, 0.0), (7, 0.0), (22, 1.0)]
MAO_CHAO = [(16, -0.50, 0.25), (22, -0.55, 0.25), (30, -0.62, 0.30), (45, -0.66, 0.29)]   # (frente, lado) da mão no chão
H_MAO = 0.035

def mao_chao(l, fr):
    ks = [(t, Vector((f, lat * lado(l), 0))) for t, f, lat in MAO_CHAO]
    v = spline(ks, fr); return V(v.x, v.y, CHAO + H_MAO)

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

# ---------------------------------------------------------------- pose de um quadro
# DZ[fr]: correção da altura do quadril (malha); SOBE[(fr, membro)]: quanto o alvo do pé/mão sobe para não entrar no chão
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
    wp = suave(W_PE, fr)
    for l in ("Left", "Right"):
        pe = PES[l]; fora = fora_de(l)
        polo = P(l + "UpLeg") + (F * (1 - wp) + U * wp).normalized() * 0.6 + fora * 0.12
        b = V(spline(pe["f"], fr) + D_BOLA, spline(pe["lat"], fr), O.z + 0.014 + spline(pe["z"], fr))
        p = spline(pe["p"], fr); a_pe = tornozelo_pitch(b, p)
        if wp < 1e-4:
            for _ in range(40):
                ik2(l + "UpLeg", l + "Leg", l + "Foot", a_pe, polo)
                if tz_de(l, p) <= 18.0 or p >= 40: break
                p += 1.0; a_pe = tornozelo_pitch(b, p)
        a = lerp(a_pe, spline(pe["chao"], fr), wp) + U * SOBE.get((fr, l + "Pe"), 0.0)
        ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        # orientação do pé: em pé = pela inclinação no chão; no chão = solto em relação à canela, ponta um pouco esticada
        R_pe = (Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]).to_quaternion()
        R_solto = (Quaternion(EIXO, math.radians(-15)).to_matrix() @ Wm(l + "Foot").to_3x3().normalized()).to_quaternion()
        Rf = R_pe.slerp(R_solto, wp).to_matrix()
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if p > 0 and wp < 0.5:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 35) * (1 - 2 * wp))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_real(l)))
    wm = suave(W_MAO, fr)
    for l in ("Left", "Right"):
        fora = fora_de(l); sh = P(l + "Arm")
        solto = sh + (-U + fora * 0.30 + F * 0.08).normalized() * BRACO
        jogado = sh + (-U * 0.75 + fora * 0.55 - F * 0.12).normalized() * BRACO
        alvo = lerp(lerp(solto, jogado, suave(BAL, fr)), mao_chao(l, fr), wm) + U * SOBE.get((fr, l + "Mao"), 0.0)
        polo = sh + lerp(-F * 0.25 - U * 0.12 + fora * 0.16, fora * 0.35 + U * 0.10, wm)
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        Rm = quadro_mao(l, ante, -fora).to_quaternion().slerp(quadro_mao(l, ante, -U).to_quaternion(), wm).to_matrix()
        def mao():
            Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        mao()
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 25), (2, 35), (3, 20)):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
                pb.rotation_euler = (math.radians(ang * (1 - 0.7 * wm)), 0, 0)      # no chão a mão abre e apoia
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
    return info

def suavizar_max(vals, r=2, passes=2):
    """nunca menos que o necessário (máximo dos vizinhos) e depois média: sem tremor"""
    n = len(vals); d = [max(vals[max(0, i - r):i + r + 1]) for i in range(n)]
    for _ in range(passes): d = [sum(d[max(0, i - r):i + r + 1]) / len(d[max(0, i - r):i + r + 1]) for i in range(n)]
    return d

# ---------------------------------------------------------------- 1) contato com o chão pela malha
for volta in range(3):
    need = []
    for fr in range(N):
        pose(fr, braco=False)
        vs, _, fv, _ = malha()
        mz = min_z(vs, fv, exceto=EXTREM)
        d = CHAO - mz                                   # >0: entrou no chão (sobe); <0: está no ar
        if fr < TOCA: d = max(d, 0.0)                   # antes de tocar só não pode entrar
        need.append(DZ.get(fr, 0.0) + d)
        for l in ("Left", "Right"):
            for nome, partes in ((l + "Pe", PES_M[l]), (l + "Mao", MAOS_M[l])):
                dm = CHAO - min_z(vs, fv, partes=partes)
                no_chao = (suave(W_PE, fr) > 0 and nome.endswith("Pe")) or (suave(W_MAO, fr) > 0.999 and nome.endswith("Mao"))
                if dm > 0 or no_chao: SOBE[(fr, nome)] = SOBE.get((fr, nome), 0.0) + dm     # no chão: encosta (sobe ou desce)
    if volta < 2:
        for fr in range(N): DZ[fr] = need[fr]
    else:
        # o que ainda falta, sem tremor: depois de tocar, média simples; antes, só o máximo para não entrar
        # antes de tocar e depois de tocar são suavizados separados (a média não pode puxar a queda para dentro do chão)
        antes = suavizar_max([need[fr] for fr in range(TOCA)])
        depois = need[TOCA:]; depois = [(depois[max(0, i - 1)] + depois[i] + depois[min(len(depois) - 1, i + 1)]) / 3 for i in range(len(depois))]
        for fr in range(N): DZ[fr] = antes[fr] if fr < TOCA else depois[fr - TOCA]
print("correção do quadril (cm):", [round(DZ[f] * 100, 1) for f in range(N)])
for k in list(SOBE):
    pass
for l in ("Left", "Right"):
    for nome in (l + "Pe", l + "Mao"):
        sv = [SOBE.get((f, nome), 0.0) for f in range(N)]
        sv = [(sv[max(0, i - 1)] + sv[i] + sv[min(N - 1, i + 1)]) / 3 for i in range(N)]
        for f in range(N): SOBE[(f, nome)] = sv[f]

# ---------------------------------------------------------------- 2) corpo sólido: giro do cotovelo
NOME = "reacao_cair"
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
    print(l, "giro do cotovelo (graus):", [round(x) for x in dil])
MEDIR = False

# mãos e pés: passada final com o quadril já corrigido (encostam no chão sem entrar)
def extremidades(so_sobe):
    for fr in range(N):
        pose(fr, folga=False); vs, _, fv, _ = malha()   # pose final (com o giro do cotovelo)
        for l in ("Left", "Right"):
            for nome, partes in ((l + "Pe", PES_M[l]), (l + "Mao", MAOS_M[l])):
                dm = CHAO - min_z(vs, fv, partes=partes)
                no_chao = (suave(W_PE, fr) > 0 and nome.endswith("Pe")) or (suave(W_MAO, fr) > 0.999 and nome.endswith("Mao"))
                if dm > 0 or (no_chao and not so_sobe): SOBE[(fr, nome)] = SOBE.get((fr, nome), 0.0) + dm
for _ in range(2): extremidades(False)
for l in ("Left", "Right"):
    for nome in (l + "Pe", l + "Mao"):
        sv = [SOBE.get((f, nome), 0.0) for f in range(N)]
        sv = [max(sv[max(0, i - 1):i + 2]) for i in range(N)]
        sv = [(sv[max(0, i - 1)] + sv[i] + sv[min(N - 1, i + 1)]) / 3 for i in range(N)]
        for f in range(N): SOBE[(f, nome)] = sv[f]
for _ in range(4): extremidades(True)        # braço esticado: subir o alvo sobe a mão só em parte, repete

# ---------------------------------------------------------------- 3) grava
LOG = []
for fr in range(N):
    info = pose(fr)
    vs, _, fv, _ = malha()
    chao_cm = round((min_z(vs, fv) - CHAO) * 100, 1)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    LOG.append(f"{fr:2d} E {info['Left']} D {info['Right']} folga mãoE {info['LeftM']} cm  mãoD {info['RightM']} cm  ponto_mais_baixo {chao_cm} cm")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros"); print("\n".join(LOG))
