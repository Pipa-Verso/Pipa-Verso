# Rolamento de parkour (05/10/2026, tarefa 5: "ta faltando animação de rolar no chão"). Serve para o botão de rolar
# (esquiva, correndo) e para o rolamento automático ao cair de alto. Mesmo método do pulo aprovado: cada quadro
# calculado (splines no tempo + IK), e a ALTURA do quadril vem da malha: em todo quadro o ponto mais baixo do corpo fica
# exatamente no chão (rola encostando, nunca afunda nem flutua).
#  q0  apoio correndo, tronco inclinado
#  q0-6  mergulho: o corpo inclina para a frente, as mãos vão ao chão à frente e apoiam
#  q6-17 rola na diagonal (ombro direito -> costas -> quadril esquerdo), coluna enrolada, queixo no peito, joelhos no peito
#  q17-21 os pés chegam no chão embaixo do quadril
#  q21-26 levanta já correndo
# Clipe no lugar (o jogo move a cápsula para a frente). Grava só a ação "rolar".
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
ss = g["ss"]; lerp = g["lerp"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
H_ANK = g["H_ANK"]; D_BOLA = g["D_BOLA"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
NOME = "rolar"; N = 27
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
LAT = {l: (A0[l] - O).dot(L) for l in ("Left", "Right")}
MH0 = Wm("Hips").copy(); HIP0 = MH0.translation.copy()
JUNTA = {l: P(l + "UpLeg") - HIP0 for l in ("Left", "Right")}        # quadril -> junta da coxa (repouso)
OMBRO = {l: P(l + "Arm") - HIP0 for l in ("Left", "Right")}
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
def p_para_tz(l, tz):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(ANG_S0 + tz)) @ c
    return math.degrees(math.atan2(-pe.dot(U), pe.dot(F)))
def pitch_ok(l, p, alto=20, baixo=-35):
    tz = tz_de(l, p)
    return p_para_tz(l, alto) if tz > alto else p_para_tz(l, baixo) if tz < baixo else p

# ---------------------------------------------------------------- trajetórias
EIXO_ROLA = (Quaternion(U, math.radians(28)) @ EIXO).normalized()     # eixo diagonal: ombro direito -> quadril esquerdo
TETA = [(0, 14.0), (3, 38.0), (6, 92.0), (9, 160.0), (12, 222.0), (15, 278.0), (18, 324.0), (21, 354.0), (24, 370.0), (26, 374.0)]
ENROLA = [(0, 0.0), (3, 20.0), (6, 60.0), (16, 66.0), (20, 30.0), (24, 6.0), (26, 0.0)]      # coluna enrolada (bola)
QUEIXO = [(0, 0.0), (3, 20.0), (6, 45.0), (17, 45.0), (21, 12.0), (26, 0.0)]
HZ0 = [(0, 0.70), (4, 0.55), (7, 0.40), (12, 0.34), (17, 0.38), (21, 0.52), (24, 0.68), (26, 0.70)]   # chute (a malha corrige)
# pernas: peso "no chão (mundo)" x "encolhida (relativa ao corpo)"
W_PERNA = [(0, 0.0), (6, 0.0), (9, 1.0), (17, 1.0), (21, 0.0), (26, 0.0)]          # pés empurram o chão até o ombro encostar
# pé direito apoiado no começo (bola fixa, calcanhar sobe ao empurrar); no fim os dois pés pousam embaixo do quadril
BOLA_D0 = V(0.04 + D_BOLA, LAT["Right"], O.z + 0.014)
PE_FIM = {"Left": V(0.04, LAT["Left"], O.z + H_ANK), "Right": V(-0.10, LAT["Right"], O.z + H_ANK)}
ENCOLHE = {"Left": Vector((0.0, 0.0, 0.0)), "Right": Vector((0.0, 0.0, 0.0))}
# mãos: chão (mundo) no mergulho, encolhidas no peito no rolamento, balanço de corrida no fim
MAO_CHAO = {"Left": V(0.42, 0.13, O.z + 0.05), "Right": V(0.46, -0.15, O.z + 0.05)}
W_MAO_CHAO = [(0, 0.0), (3, 0.6), (5, 1.0), (7, 1.0), (10, 0.0), (26, 0.0)]
W_MAO_PEITO = [(0, 0.0), (6, 0.0), (10, 1.0), (17, 1.0), (21, 0.0), (26, 0.0)]

def rot_quadril(teta):
    return Quaternion(EIXO_ROLA, math.radians(-teta)) @ MH0.to_quaternion()

def pose(fr, hz):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    teta = spline(TETA, fr); Rq = Quaternion(EIXO_ROLA, math.radians(-teta))
    Mh = (Rq @ MH0.to_quaternion()).to_matrix().to_4x4(); Mh.translation = O + U * (hz - O.z)
    Mh = Mh @ Matrix.Diagonal(MH0.to_scale().to_4d()); setW("Hips", Mh)
    lat_c = (Rq @ EIXO).normalized()                                     # eixo lateral do corpo agora
    enr = spline(ENROLA, fr)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(lat_c, math.radians(-enr / 3)))
    qx = spline(QUEIXO, fr)
    rotW("Neck", Quaternion(lat_c, math.radians(-qx * 0.6))); rotW("Head", Quaternion(lat_c, math.radians(-qx * 0.4)))
    hip = P("Hips"); info = {}
    # ---- pernas
    for l in ("Right", "Left"):
        fora = fora_de(l); wl = spline(W_PERNA, fr)
        junta = P(l + "UpLeg")
        # encolhida: tornozelo perto da bunda, joelho no peito (no referencial do corpo girado)
        enc = junta + Rq @ (F * 0.08 - U * 0.24 + fora * 0.03)
        if fr <= 9:
            p_ap = spline([(0, 0.0), (3, 25.0), (6, 40.0), (9, 40.0)], fr)
            bola = BOLA_D0 if l == "Right" else V(-0.02 + D_BOLA, LAT["Left"], O.z + 0.014)
            chao = tornozelo_pitch(bola, p_ap) if (l == "Right" or fr >= 3) else lerp(V(-0.30, LAT["Left"], O.z + 0.25), tornozelo_pitch(bola, p_ap), ss(fr / 3))
        else:
            chao = PE_FIM[l]; p_ap = 0.0
        a = lerp(chao, enc, ss(wl))
        if a.z < O.z + H_ANK: a = a + U * (O.z + H_ANK - a.z)            # o pé nunca passa do chão
        polo = junta + Rq @ (F * 0.6 + U * 0.25 + fora * 0.05) if wl > 0.5 else junta + F * 0.6 + fora * 0.05
        ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        p = lerp(p_ap, 20.0, ss(wl))
        # pé: no chão segue o mundo; encolhido segue o corpo
        Rf_m = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Rf_c = (Rq @ Quaternion(EIXO, math.radians(-25)).to_matrix().to_quaternion()).to_matrix() @ RF[l]
        Rf = Rf_m.to_quaternion().slerp(Rf_c.to_quaternion(), ss(wl)).to_matrix()
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if wl < 0.5 and p_ap > 0:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p_ap, 40))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(wl, 2), round((P(l + "Foot") - a).length, 3))
    # ---- braços
    for l in ("Right", "Left"):
        fora = fora_de(l); sh = P(l + "Arm")
        wc = spline(W_MAO_CHAO, fr); wp = spline(W_MAO_PEITO, fr)
        corre = sh + (F * (0.22 if l == "Right" else -0.18) - U * 0.22) + fora * 0.06
        peito = P("Spine2") + Rq @ (F * 0.16 - fora * 0.04 - U * 0.02)
        alvo = lerp(lerp(corre, peito, ss(wp)), MAO_CHAO[l], ss(wc))
        Rm_chao = quadro_mao(l, (F + fora * 0.2).normalized(), -U)
        if wc > 0.01: alvo_p = MAO_CHAO[l] - Rm_chao @ OFF[l]; alvo = lerp(alvo, alvo_p, ss(wc))
        polo = sh + Rq @ (-U * 0.3 - F * 0.2 + fora * 0.3)
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        Rm_solto = quadro_mao(l, ante, -fora)
        Rm = Rm_solto.to_quaternion().slerp(Rm_chao.to_quaternion(), ss(wc)).to_matrix()
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 15), (2, 25), (3, 15)):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang * (1 - 0.8 * wc)), 0, 0)
        upd()
        # a mão saindo do chão nunca entra nele: mede a ponta dos dedos e sobe o punho o que faltar
        for _ in range(3):
            pontas = [G.matrix_world @ G.pose.bones[f"{l}Hand{d}3"].tail for d in ("Index", "Middle", "Ring", "Pinky", "Thumb")]
            falta = (O.z + 0.012) - min(p.z for p in pontas)
            if falta <= 0.001: break
            alvo = P(l + "Hand") + U * falta
            ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
            Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    return info

MESH = bpy.data.objects["Default"]
GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
EH_PE = [d.startswith(("LeftFoot", "RightFoot", "LeftToe", "RightToe")) for d in DONO]
EH_MAO = [d.startswith(("LeftHand", "RightHand")) for d in DONO]
def mais_baixo(fr=None):
    """ponto mais baixo do corpo; pés no chão e mãos apoiadas não contam (já estão no chão pela IK)"""
    sem_pe = fr is not None and (fr <= 8 or fr >= 20)
    sem_mao = fr is not None and spline(W_MAO_CHAO, fr) > 0.3
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world; z = 9.0
    for i, v in enumerate(me.vertices):
        if (sem_pe and EH_PE[i]) or (sem_mao and EH_MAO[i]): continue
        z = min(z, (W @ v.co).z)
    MESH.evaluated_get(dg).to_mesh_clear(); return z - O.z

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for o in ("laje_escalar_ref", "escada_mao_ref", "laje_ref"):
    ob = bpy.data.objects.get(o)
    if ob: ob.hide_set(True)
# altura do quadril: o ponto mais baixo da malha encosta no chão (3 rodadas, suavizada no tempo)
hz = [spline(HZ0, i) for i in range(N)]
# só no rolamento (q7-q19) o quadril é posto pela malha; fora disso segue a curva (pés no chão pela IK); mistura suave
def peso_malha(i): return ss((i - 5) / 3.0) * (1 - ss((i - 19) / 3.0))
for rodada in range(8):
    novo = []
    for i in range(N):
        pose(i, hz[i]); alvo = hz[i] - mais_baixo(i)
        w = peso_malha(i); novo.append(lerp(spline(HZ0, i), alvo, w) if w < 1 else alvo)
    hz = [sum(novo[max(0, i - 1):i + 2]) / len(novo[max(0, i - 1):i + 2]) for i in range(N)] if rodada < 6 else novo
LOG = []
for i in range(N):
    info = pose(i, hz[i]); folga = mais_baixo()        # aqui conta o corpo todo (pés e mãos também)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    LOG.append(f"{i:2d} quadril {hz[i]:.3f} chão {folga * 100:+.1f} cm  D {info['Right']} E {info['Left']}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print("\n".join(LOG))
