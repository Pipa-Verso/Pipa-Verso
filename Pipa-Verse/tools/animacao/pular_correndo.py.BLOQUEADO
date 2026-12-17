# Pulo correndo (05/10/2026, tarefa 5 da lista de 01/10: "o pulo correndo ta sendo o mesmo de pulo parado").
# Mesmo método da escalada aprovada: cada quadro calculado (trajetórias em spline no tempo + IK), nada de pose-chave.
# Física do jogo (Jogador: pulo 6,5 m/s, gravidade 22): 0,59 s no ar (~18 quadros a 30 fps). Clipe no lugar (o jogo move a
# cápsula); o quadril só faz o sobe/desce do próprio corpo.
#  q0  apoio da perna direita embaixo do corpo (saindo da corrida), tronco inclinado para a frente
#  q0-5 impulso: a perna direita estica e empurra com a ponta do pé; o joelho esquerdo sobe até a altura do quadril;
#       braço direito vai para a frente, esquerdo para trás (oposto às pernas)
#  q5-14 voo: pernas abertas em passada (joelho esquerdo alto na frente, canela pendurada; perna direita para trás,
#       joelho levemente dobrado, pé apontando para trás); braços alternados
#  q14-20 a perna esquerda estica para a frente para receber o corpo; a direita vem acompanhando; braços descem
# Grava só a ação "pular_correndo" (nova).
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
NOME = "pular_correndo"; FPS = 30; N = 21
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
LAT = {l: (A0[l] - O).dot(L) for l in ("Left", "Right")}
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

# ---------------------------------------------------------------- tornozelo (limites 20° para cima / 35° para baixo)
def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0
def p_para_tz(l, tz):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(ANG_S0 + tz)) @ c
    return math.degrees(math.atan2(-pe.dot(U), pe.dot(F)))
def pitch_ok(l, p, alto=20, baixo=-35):
    tz = tz_de(l, p)
    return p_para_tz(l, alto) if tz > alto else p_para_tz(l, baixo) if tz < baixo else p

# ---------------------------------------------------------------- trajetórias (quadro, valor)
QZ = [(0, 0.700), (3, 0.735), (6, 0.770), (10, 0.785), (14, 0.770), (18, 0.745), (20, 0.735)]
INC = [(0, 13.0), (4, 11.0), (8, 8.0), (14, 7.0), (20, 6.0)]                    # tronco para a frente
GIRO = [(0, -6.0), (5, 7.0), (12, 8.0), (20, 2.0)]                              # bacia gira para o lado da perna da frente
# pé direito: apoio (bola fixa) e calcanhar subindo até a ponta empurrar; depois perna de trás
BOLA_D = V(0.06 + D_BOLA, LAT["Right"], O.z + 0.014)
PD_APOIO = [(0, 0.0), (2, 18.0), (4, 40.0)]                                      # inclinação do pé no apoio (calcanhar sobe)
PD = [(4, None), (7, V(-0.32, LAT["Right"], 0.28)), (11, V(-0.48, LAT["Right"], 0.40)), (15, V(-0.30, LAT["Right"], 0.36)),
      (20, V(0.02, LAT["Right"], 0.26))]
PD_P = [(4, 40.0), (8, 35.0), (12, 25.0), (16, 10.0), (20, 5.0)]
PE = [(0, V(-0.32, LAT["Left"], 0.26)), (3, V(0.06, LAT["Left"], 0.42)), (6, V(0.40, LAT["Left"], 0.48)), (10, V(0.45, LAT["Left"], 0.46)),
      (14, V(0.43, LAT["Left"], 0.30)), (18, V(0.33, LAT["Left"], 0.12)), (20, V(0.30, LAT["Left"], 0.10))]   # joelho alto na frente
PE_P = [(0, 30.0), (4, 5.0), (8, 0.0), (14, -5.0), (18, -8.0), (20, -8.0)]
# mãos: punho relativo ao ombro (frente F, cima U), cotovelos ~90°
MD = [(0, -F * 0.16 - U * 0.30), (4, F * 0.20 - U * 0.14), (8, F * 0.27 + U * 0.02), (13, F * 0.24 - U * 0.04), (20, F * 0.10 - U * 0.24)]
ME = [(0, F * 0.18 - U * 0.27), (4, -F * 0.20 - U * 0.24), (8, -F * 0.25 - U * 0.16), (13, -F * 0.20 - U * 0.22), (20, -F * 0.02 - U * 0.31)]
ABRE = {"Left": [(0, 0.06), (8, 0.12), (20, 0.07)], "Right": [(0, 0.06), (8, 0.10), (20, 0.07)]}

def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = O + U * (spline(QZ, fr) - O.z); setW("Hips", Mh)
    inc = spline(INC, fr); giro = spline(GIRO, fr)
    rotW("Hips", Quaternion(U, math.radians(giro)))
    rotW("Hips", Quaternion(EIXO, math.radians(-inc * 0.35)))
    for b in ("Spine", "Spine1", "Spine2"):
        rotW(b, Quaternion(EIXO, math.radians(-inc * 0.65 / 3)))
        rotW(b, Quaternion(U, math.radians(-giro * 0.45)))                # ombros contra a bacia
    rotW("Neck", Quaternion(EIXO, math.radians(inc * 0.5)))               # olha para a frente
    rotW("Head", Quaternion(EIXO, math.radians(inc * 0.3)))
    info = {}
    # ---- pernas
    for l in ("Right", "Left"):
        fora = fora_de(l)
        polo = P(l + "UpLeg") + F * 0.6 + fora * 0.05
        if l == "Right" and fr <= 4:
            p = spline(PD_APOIO, fr); a = tornozelo_pitch(BOLA_D, p)
            for _ in range(30):
                ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
                if tz_de(l, p) <= 18.0 or p >= 45: break
                p += 1.0; a = tornozelo_pitch(BOLA_D, p)
        elif l == "Right":
            a4 = tornozelo_pitch(BOLA_D, 40.0)
            knots = [(4, a4)] + [(k, v) for k, v in PD[1:]]
            a = spline(knots, fr); p = spline(PD_P, fr)
            polo = P(l + "UpLeg") + F * 0.6 - U * 0.1 + fora * 0.05
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        else:
            a = spline(PE, fr); p = spline(PE_P, fr)
            polo = P(l + "UpLeg") + F * 0.6 + U * 0.25 + fora * 0.05
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        p = pitch_ok(l, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if l == "Right" and fr <= 5 and p > 0:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 35))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_de(l, p)), round((P(l + "Foot") - a).length, 3))
    # ---- braços
    for l, trilha in (("Right", MD), ("Left", ME)):
        fora = fora_de(l); sh = P(l + "Arm")
        alvo = sh + spline(trilha, fr) + fora * spline(ABRE[l], fr)
        polo = sh - U * 0.30 - F * 0.20 + fora * 0.30
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        # punho reto: a mão segue o antebraço (só 8° de dobra natural), palma virada para o corpo
        antebraco = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        lado_dobra = (-fora - antebraco * (-fora).dot(antebraco)).normalized()
        y_t = (antebraco * math.cos(math.radians(8)) + lado_dobra * math.sin(math.radians(8))).normalized()
        Rm = quadro_mao(l, y_t, -fora)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 15), (2, 25), (3, 15)):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        upd()
    return info

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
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
    LOG.append(f"{i:2d} D {info['Right']} E {info['Left']}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print("\n".join(LOG))
