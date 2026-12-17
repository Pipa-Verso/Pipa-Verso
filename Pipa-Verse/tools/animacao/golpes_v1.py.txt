# Golpes do avatar (05/10/2026, tarefa 5: "não tem opção de bater em ninguém, nem de dar soco, nem chutar").
# Escolha do Eduardo: combo de briga de rua — 1º aperto soco direto (mão esquerda, a da frente), 2º cruzado (direita),
# outro botão chute frontal. Mesmo método das aprovadas: cada quadro calculado (splines no tempo + IK).
# GOLPE = "soco_direto" | "soco_cruzado" | "chute". Cada clipe começa e termina na guarda.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
ss = g["ss"]; lerp = g["lerp"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
H_ANK = g["H_ANK"]; D_BOLA = g["D_BOLA"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
GOLPE = globals().get("GOLPE", "soco_direto")
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
LAT = {l: (A0[l] - O).dot(L) for l in ("Left", "Right")}
MH0 = Wm("Hips").copy()
def V(f, lat, z): return O + F * f + L * lat + U * (z - O.z)
def fora_de(l): return L if l == "Left" else -L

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

def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0

# ---------------------------------------------------------------- guarda (base de todos os golpes)
PE_GUARDA = {"Left": (0.12, 0.10), "Right": (-0.13, -0.11)}            # (frente, lado) dos tornozelos
HZ_GUARDA = 0.705
def bola(l, f=None, lat=None):
    f0, l0 = PE_GUARDA[l]
    return V((f if f is not None else f0) + D_BOLA, lat if lat is not None else l0, O.z + 0.014)
def guarda_mao(l, sh):
    """punho fechado na frente do queixo, cotovelo para baixo"""
    fora = fora_de(l)
    return sh + F * 0.20 + U * 0.02 - fora * 0.07

# ---------------------------------------------------------------- roteiros dos golpes: (quadro, valor)
if GOLPE == "soco_direto":
    N = 19
    GIRO = [(0, 0.0), (2, -4.0), (5, -14.0), (8, -10.0), (13, -2.0), (18, 0.0)]          # ombro esquerdo vai à frente
    INC = [(0, 6.0), (5, 11.0), (10, 8.0), (18, 6.0)]
    HZ = [(0, HZ_GUARDA), (5, HZ_GUARDA - 0.015), (18, HZ_GUARDA)]
    QF = [(0, 0.0), (5, 0.04), (12, 0.01), (18, 0.0)]                                   # peso vai um pouco para a frente
    SOCO = {"Left": [(0, 0.0), (2, 0.15), (5, 1.0), (7, 1.0), (12, 0.15), (15, 0.0), (18, 0.0)]}
    PE_P = {"Left": [(0, 0.0)], "Right": [(0, 0.0), (5, 12.0), (12, 4.0), (18, 0.0)]}
elif GOLPE == "soco_cruzado":
    N = 22
    GIRO = [(0, 0.0), (2, 6.0), (6, 30.0), (9, 26.0), (15, 6.0), (21, 0.0)]              # quadril e ombro direito giram
    INC = [(0, 6.0), (6, 14.0), (11, 10.0), (21, 6.0)]
    HZ = [(0, HZ_GUARDA), (6, HZ_GUARDA - 0.025), (21, HZ_GUARDA)]
    QF = [(0, 0.0), (6, 0.07), (14, 0.02), (21, 0.0)]
    SOCO = {"Right": [(0, 0.0), (2, 0.1), (6, 1.0), (8, 1.0), (14, 0.15), (18, 0.0), (21, 0.0)]}
    PE_P = {"Left": [(0, 0.0)], "Right": [(0, 0.0), (3, 18.0), (6, 34.0), (10, 30.0), (16, 8.0), (21, 0.0)]}   # calcanhar de trás gira
else:   # chute frontal com a perna direita (a de trás)
    N = 27
    GIRO = [(0, 0.0), (6, 8.0), (11, 10.0), (18, 4.0), (26, 0.0)]
    INC = [(0, 6.0), (6, -4.0), (10, -8.0), (16, -2.0), (26, 6.0)]                      # tronco vai para trás no chute
    HZ = [(0, HZ_GUARDA), (4, HZ_GUARDA + 0.02), (10, HZ_GUARDA + 0.03), (20, HZ_GUARDA + 0.01), (26, HZ_GUARDA)]
    QF = [(0, 0.0), (5, 0.06), (11, 0.05), (20, 0.02), (26, 0.0)]
    SOCO = {}
    PE_P = {"Left": [(0, 0.0), (6, 14.0), (14, 14.0), (22, 4.0), (26, 0.0)], "Right": [(0, 0.0)]}
    # tornozelo direito: sai de trás, joelho sobe (engatilha), estica na frente na altura do quadril, volta, pousa atrás
    CHUTE = [(0, None), (3, V(-0.10, -0.10, 0.20)), (7, V(0.18, -0.08, 0.45)), (11, V(0.52, -0.06, 0.62)), (13, V(0.52, -0.06, 0.62)),
             (17, V(0.18, -0.08, 0.42)), (22, V(-0.08, -0.10, 0.18)), (26, None)]
    CHUTE_P = [(0, 0.0), (5, 25.0), (11, 40.0), (14, 40.0), (20, 15.0), (26, 0.0)]

def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    giro = spline(GIRO, fr); inc = spline(INC, fr)
    Mh = Wm("Hips"); Mh.translation = O + F * spline(QF, fr) + U * (spline(HZ, fr) - O.z); setW("Hips", Mh)
    rotW("Hips", Quaternion(U, math.radians(18 + giro * 0.5)))          # guarda: corpo meio de lado (ombro esquerdo à frente)
    rotW("Hips", Quaternion(EIXO, math.radians(-inc * 0.3)))
    for b in ("Spine", "Spine1", "Spine2"):
        rotW(b, Quaternion(U, math.radians((giro * 0.5 - 4) / 3)))
        rotW(b, Quaternion(EIXO, math.radians(-inc * 0.7 / 3)))
    rotW("Neck", Quaternion(U, math.radians(-(18 + giro) * 0.6))); rotW("Head", Quaternion(U, math.radians(-(18 + giro) * 0.4)))
    rotW("Neck", Quaternion(EIXO, math.radians(inc * 0.5 - 6)))          # queixo um pouco para baixo, olhos no alvo
    info = {}
    # ---- pernas
    for l in ("Left", "Right"):
        fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.18
        if GOLPE == "chute" and l == "Right" and 0 < fr < 26:
            a_b = tornozelo_pitch(bola(l), 0.0)
            knots = [(0, a_b)] + [(k, v) for k, v in CHUTE[1:-1]] + [(26, a_b)]
            a = spline(knots, fr); p = spline(CHUTE_P, fr)
            polo = P(l + "UpLeg") + F * 0.6 + U * 0.3 + fora * 0.05
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO)
            tz = tz_de(l, p)
            if tz < -35: p = p - (-35 - tz)
            if tz > 20: p = p + (tz - 20)
        else:
            p = spline(PE_P[l], fr); b = bola(l); a = tornozelo_pitch(b, p)
            for _ in range(40):
                ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
                if tz_de(l, p) <= 18.0 or p >= 40: break
                p += 1.0; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if p > 0 and not (GOLPE == "chute" and l == "Right" and 0 < fr < 26):
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 35))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_de(l, p)), round((P(l + "Foot") - a).length, 3))
    # ---- braços: guarda e soco (punho fechado, nós dos dedos para a frente, palma para baixo no impacto)
    for l in ("Left", "Right"):
        fora = fora_de(l); sh = P(l + "Arm")
        w = spline(SOCO[l], fr) if l in SOCO else 0.0
        alvo_g = guarda_mao(l, sh)
        alvo_s = O + F * 0.62 + U * (1.02 - O.z) - fora * 0.02                # rosto do outro, na linha do ombro
        if (alvo_s - sh).length > 0.40: alvo_s = sh + (alvo_s - sh).normalized() * 0.40
        if GOLPE == "chute": alvo_g = alvo_g + U * 0.02 - F * 0.02            # no chute a guarda fica mais alta e fechada
        alvo = lerp(alvo_g, alvo_s, ss(w))
        polo = lerp(sh - U * 0.35 + fora * 0.12, sh - U * 0.15 + fora * 0.30, ss(w))
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        R_g = quadro_mao(l, ante, -fora)                                       # guarda: punho reto, palma para dentro
        R_s = quadro_mao(l, ante, -U)                                          # impacto: palma para baixo
        Rm = R_g.to_quaternion().slerp(R_s.to_quaternion(), ss(w)).to_matrix()
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 85), (2, 95), (3, 70)):                         # punho fechado
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        for k, ang in ((1, 20), (2, 35), (3, 30)):
            pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        upd()
        info[l + "M"] = round((P(l + "Hand") - alvo).length, 3)
    return info

old = bpy.data.actions.get(GOLPE)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(GOLPE); acao.use_fake_user = True; G.animation_data.action = acao
for o in ("laje_escalar_ref", "escada_mao_ref", "laje_ref"):
    ob = bpy.data.objects.get(o)
    if ob: ob.hide_set(True)
LOG = []
for i in range(N):
    info = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    LOG.append(f"{i:2d} E {info['Left']} D {info['Right']} mãoE {info['LeftM']} mãoD {info['RightM']}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(GOLPE, N, "quadros"); print("\n".join(LOG))
