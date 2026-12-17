# Escalar laje de um andar (~2,8 m) — tarefa 4 da lista do Eduardo (01/10): "Lajes pequenas não dão pra subir pulando
# com a escalada". Escolha dele (05/10): "passo na parede + agarra a borda", para lajes de 2,4 a 3,2 m.
# Sequência (cada quadro calculado, nada de pose-chave interpolada pelo Blender):
#  1) agacha e balança os braços para trás; 2) salta para a parede; 3) pé direito pisa na parede (bola na parede) e
#     empurra para cima, braços sobem; 4) as duas mãos agarram a quina (dedos por cima da borda, palma na quina);
#  5) amortece pendurado, pés na parede; 6) puxa: peito sobe até a borda, pé direito sobe na parede, esquerdo solta;
#  7) as mãos viram para a laje (palmas no piso) e empurram; 8) joelho esquerdo apoia na laje, pé direito pisa na laje,
#     levanta (a mesma ideia da saída aprovada da escada de agarrar); 9) em pé, braços soltos.
# Referencial: O = pés no começo, F = para a parede, parede a DW de O, piso da laje em ZT.
# Grava SÓ a ação "escalar_laje" (nova). Não toca em nenhuma ação _APROVADA.
import bpy, math, bmesh
from mathutils import Vector, Matrix, Quaternion
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read()
src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
ss = g["ss"]; lerp = g["lerp"]; curva = g["curva"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
H_ANK = g["H_ANK"]; LEG = g["LEG"]; D_BOLA = g["D_BOLA"]; ANK_DA_BOLA = g["ANK_DA_BOLA"]; SIDE = g["SIDE"]
quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; RF = g["RF"]; tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
NOME = "escalar_laje"
FPS = 30
H = globals().get("ALTURA", 2.80)
DW = 0.85                                     # parede a 85 cm dos pés no começo
ZT = O.z + H
COXA = (P("LeftLeg") - P("LeftUpLeg")).length; CANELA = (P("LeftFoot") - P("LeftLeg")).length
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}                  # tornozelos no repouso (pés no chão)
def V(f, lat, z): return O + F * f + L * lat + U * (z - O.z)
def fora_de(l): return L if l == "Left" else -L
def lado(l): return 1.0 if l == "Left" else -1.0

# ---------------------------------------------------------------- spline no tempo (Catmull-Rom não uniforme)
def spline(knots, t):
    """knots: [(t, valor)]; velocidade contínua; zero nas pontas"""
    if t <= knots[0][0]: return knots[0][1] * 1.0 if not isinstance(knots[0][1], Vector) else knots[0][1].copy()
    if t >= knots[-1][0]: return knots[-1][1] * 1.0 if not isinstance(knots[-1][1], Vector) else knots[-1][1].copy()
    i = max(k for k in range(len(knots) - 1) if knots[k][0] <= t)
    (t0, v0), (t1, v1) = knots[i], knots[i + 1]
    def tang(k):
        if k == 0 or k == len(knots) - 1: return v0 * 0.0
        (ta, va), (tb, vb) = knots[k - 1], knots[k + 1]
        return (vb - va) / (tb - ta)
    m0, m1 = tang(i), tang(i + 1); h = t1 - t0; x = (t - t0) / h
    h00 = 2 * x ** 3 - 3 * x ** 2 + 1; h10 = x ** 3 - 2 * x ** 2 + x; h01 = -2 * x ** 3 + 3 * x ** 2; h11 = x ** 3 - x ** 2
    return v0 * h00 + m0 * (h10 * h) + v1 * h01 + m1 * (h11 * h)

# ---------------------------------------------------------------- tempos
T_AGACHA, T_SALTA = 0.18, 0.34
T_PD_PAREDE, T_PD_SOLTA = 0.50, 0.60
T_MAOS = 0.86
T_PAREDE2 = 0.97                               # os dois pés chegam na parede (pendurado)
T_PD_SOBE0, T_PD_SOBE1 = 1.30, 1.52            # pé direito sobe na parede
T_PE_SOLTA = 1.50                              # pé esquerdo sai da parede
T_VIRA0, T_VIRA1 = 1.62, 1.92                  # mãos: da quina para a laje (palmas no piso)
B0 = 2.10; DUR = 1.60; FIM = B0 + DUR
N = int(round((FIM + 0.30) * FPS)) + 1

# ---------------------------------------------------------------- quadril: (t, posição) e inclinação do tronco
def Q(f, z): return V(f, 0.0, z)
QUAD = [(0.00, Q(0.00, 0.745)), (0.18, Q(0.04, 0.635)), (0.34, Q(0.16, 0.79)), (0.46, Q(0.34, 1.10)),
        (0.52, Q(0.41, 1.25)), (0.60, Q(0.46, 1.50)), (0.74, Q(0.50, 1.88)), (T_MAOS, Q(0.52, ZT - 0.77)),
        (0.96, Q(0.50, ZT - 0.83)), (1.10, Q(0.49, ZT - 0.81)), (1.25, Q(0.50, ZT - 0.78)), (1.50, Q(0.57, ZT - 0.48)),
        (1.75, Q(0.66, ZT - 0.22)), (1.95, Q(DW - 0.12, ZT - 0.04)), (B0, Q(DW - 0.09, ZT + 0.05))]
def T(u): return B0 + u * DUR
QUAD += [(T(0.20), Q(DW - 0.06, ZT + 0.20)), (T(0.45), Q(DW - 0.03, ZT + 0.36)), (T(0.62), Q(DW + 0.04, ZT + 0.38)),
         (T(0.78), Q(DW + 0.05, ZT + 0.385)), (T(0.97), Q(DW + 0.21, ZT + 0.735)), (FIM + 0.30, Q(DW + 0.21, ZT + 0.735))]
INC = [(0.00, 3.0), (0.18, 22.0), (0.34, 12.0), (0.52, 2.0), (T_MAOS, 3.0), (1.10, 5.0), (1.25, 8.0), (1.50, 18.0),
       (1.75, 35.0), (1.95, 55.0), (B0, 60.0), (T(0.20), 66.0), (T(0.45), 80.0), (T(0.62), 80.0), (T(0.78), 70.0),
       (T(0.97), 0.0), (FIM + 0.30, 0.0)]
OLHA = [(0.00, 0.0), (0.18, -8.0), (0.40, -22.0), (T_MAOS, -25.0), (1.40, -15.0), (1.90, 10.0), (B0, 12.0),
        (T(0.60), 5.0), (FIM, 0.0), (FIM + 0.30, 0.0)]

# ---------------------------------------------------------------- joelho na laje (mesma ideia da saída aprovada)
KNEE0 = V(DW + 0.10, 0.07, ZT + 0.035)
KNEE = KNEE0.copy(); KDZ = {}
CANELA_DIR = (-F * 0.55 - U * 0.83).normalized()          # canela pendurada para trás, longe da quina
MESH = bpy.data.objects["Default"]; GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
IDX_ESQ = [v.index for v in MESH.data.vertices if v.groups and GRP[max(v.groups, key=lambda x: x.weight).group].startswith("LeftLeg")]
def folga_joelho():
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world; m = 9.0
    for i in IDX_ESQ:
        w = W @ me.vertices[i].co
        if (w - O).dot(F) > DW + 0.005: m = min(m, w.z - ZT)
    MESH.evaluated_get(dg).to_mesh_clear(); return m

# ---------------------------------------------------------------- tornozelo (mesmo cálculo da saída aprovada)
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0
def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def p_para_tz(l, tz_alvo):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(ANG_S0 + tz_alvo)) @ c
    return math.degrees(math.atan2(-pe.dot(U), pe.dot(F)))
def pitch_ok(l, p, alto=20, baixo=-35):
    tz = tz_de(l, p)
    if tz > alto: return p_para_tz(l, alto)
    if tz < baixo: return p_para_tz(l, baixo)
    return p

# ---------------------------------------------------------------- pés
def bola_chao(l): return A0[l] + F * D_BOLA - U * (H_ANK - 0.014)
def bola_parede(l, z): return V(DW - 0.012, SIDE[l], z)
def chao_laje(l): return V(DW + 0.20, SIDE[l], ZT + H_ANK)
PE_D_PAREDE1, PE_PAREDE_H, PE_D_ALTO = 0.95, ZT - 1.02, ZT - 0.56
def pe_estado(l, s):
    """('chao', p) | ('parede', z) | ('voo', pontos, u, p0, p1) | ('pend',) | estados da laje"""
    if s < T_SALTA:
        return ('chao', 35.0 * ss((s - 0.22) / (T_SALTA - 0.22)) if s > 0.22 else 0.0)
    if l == "Right":
        if s < T_PD_PAREDE: return ('voo', 'salto_d', (s - T_SALTA) / (T_PD_PAREDE - T_SALTA))
        if s < T_PD_SOLTA: return ('parede', PE_D_PAREDE1)
        if s < T_PAREDE2: return ('voo', 'parede_d', (s - T_PD_SOLTA) / (T_PAREDE2 - T_PD_SOLTA))
        if s < T_PD_SOBE0: return ('parede', PE_PAREDE_H)
        if s < T_PD_SOBE1: return ('voo', 'sobe_parede_d', (s - T_PD_SOBE0) / (T_PD_SOBE1 - T_PD_SOBE0))
        if s < B0: return ('parede', PE_D_ALTO)
        u = (s - B0) / DUR
        if u < 0.32: return ('parede', PE_D_ALTO)
        if u < 0.56: return ('sobe', (u - 0.32) / 0.24)
        return ('laje',)
    if s < T_PAREDE2: return ('voo', 'salto_e', (s - T_SALTA) / (T_PAREDE2 - T_SALTA))
    if s < T_PE_SOLTA: return ('parede', PE_PAREDE_H)
    if s < B0: return ('voo', 'solta_e', (s - T_PE_SOLTA) / (B0 - T_PE_SOLTA))
    u = (s - B0) / DUR
    if u < 0.03: return ('voo', 'solta_e', 1.0)
    if u < 0.30: return ('ajoelha', (u - 0.03) / 0.27)
    if u < 0.66: return ('joelho',)
    if u < 0.95: return ('levanta', (u - 0.66) / 0.29)
    return ('laje',)

def tornozelo_parede(l, z, p): return tornozelo_pitch(bola_parede(l, z), p)
def caminho_voo(l, nome, u, hp):
    """pontos do tornozelo no voo (mundo) e pitch; hp = quadril atual (para o pé que balança solto)"""
    if nome == 'salto_d':
        a0 = tornozelo_pitch(bola_chao(l), 35); a1 = tornozelo_parede(l, PE_D_PAREDE1, -70)
        pts = [a0, a0 + U * 0.10 - F * 0.05, lerp(a0, a1, 0.5) + U * 0.10, a1 - F * 0.10 + U * 0.02, a1]
        return curva(pts, u), lerp(35, -70, ss(u))
    if nome == 'parede_d':
        a0 = tornozelo_parede(l, PE_D_PAREDE1, -70); a1 = tornozelo_parede(l, PE_PAREDE_H, -70)
        pts = [a0, a0 - F * 0.12 + U * 0.05, lerp(a0, a1, 0.5) - F * 0.18, a1 - F * 0.08, a1]
        return curva(pts, u), -70.0
    if nome == 'sobe_parede_d':
        a0 = tornozelo_parede(l, PE_PAREDE_H, -70); a1 = tornozelo_parede(l, PE_D_ALTO, -70)
        pts = [a0, a0 - F * 0.10 + U * 0.04, lerp(a0, a1, 0.5) - F * 0.14, a1 - F * 0.07, a1]
        return curva(pts, u), -70.0
    if nome == 'salto_e':
        # pé esquerdo sai do chão, fica dobrado embaixo do corpo e chega na parede junto do direito (pendurado)
        a0 = tornozelo_pitch(bola_chao(l), 35); a1 = tornozelo_parede(l, PE_PAREDE_H, -70)
        meio = lambda tt: spline(QUAD, tt) + L * SIDE[l] + F * 0.10 - U * 0.42
        pts = [a0, a0 + U * 0.12, meio(0.50), meio(0.70), a1 - F * 0.15, a1]
        return curva(pts, u), lerp(35, -70, ss(u))
    if nome == 'solta_e':
        # sai da parede e fica pendurado/dobrado embaixo do corpo, atrás da linha da parede
        a0 = tornozelo_parede(l, PE_PAREDE_H, -70)
        alvo = hp + L * SIDE[l] - F * 0.12 - U * 0.50
        alvo = alvo if (alvo - O).dot(F) < DW - 0.12 else alvo - F * ((alvo - O).dot(F) - (DW - 0.12))
        return lerp(a0, alvo, ss(min(1.0, u / 0.35))), lerp(-70, -10, ss(min(1.0, u / 0.35)))
    raise ValueError(nome)

# ---------------------------------------------------------------- mãos
def quadro_gancho(l):
    """mão agarrada na quina: dedos sobem pela parede e dobram por cima da borda, palma virada para a parede"""
    y_t = (U * 0.85 + F * 0.50 + fora_de(l) * 0.10).normalized()
    return quadro_mao(l, y_t, F)
def mao_gancho(l):
    Rm = quadro_gancho(l); K = V(DW - 0.014, lado(l) * 0.17, ZT + 0.006)
    return K - Rm @ OFF[l], Rm
def mao_laje(l, f):
    Rm = quadro_mao(l, (F + fora_de(l) * 0.25).normalized(), -U)
    K = V(DW + f, lado(l) * 0.15, ZT + 0.03)
    return K - Rm @ OFF[l], Rm
def mao_solta(l):
    sh = P(l + "Arm"); fora = fora_de(l)
    return sh - U * 0.36 + fora * 0.13 + F * 0.05, quadro_mao(l, (-U + fora * 0.15).normalized(), -fora)
BALANCO = [(0.00, -U * 0.40 + F * 0.02), (0.18, -U * 0.30 - F * 0.22), (0.34, F * 0.28 - U * 0.05),
           (0.50, F * 0.20 + U * 0.30), (0.70, F * 0.12 + U * 0.38), (T_MAOS, F * 0.12 + U * 0.38)]
MAOS_LAJE = {"Right": [(T(0.30), T(0.45), 0.10, 0.36), (T(0.56), T(0.80), 0.36, None)],
             "Left": [(T(0.38), T(0.53), 0.10, 0.36), (T(0.55), T(0.80), 0.36, None)]}
def mao_alvo(l, s):
    """(alvo do punho, rotação, modo dos dedos, polo do cotovelo)"""
    fora = fora_de(l); sh = P(l + "Arm")
    polo_baixo = sh - U * 0.35 + fora * 0.30 - F * 0.10
    polo_gancho = sh - U * 0.30 + fora * 0.35 - F * 0.15
    polo_puxa = sh - U * 0.35 - F * 0.30 + fora * 0.25
    polo_laje = sh + fora * 0.35 - F * 0.20 + U * 0.10
    if s < T_MAOS:
        livre = sh + spline(BALANCO, s)
        Rl = quadro_mao(l, (spline(BALANCO, s).normalized() * 0.6 + fora * 0.15 + U * 0.25).normalized(), F if s > 0.34 else -fora)
        if s < 0.62: return livre, Rl, 'solto', polo_baixo
        a1, R1 = mao_gancho(l); w = ss((s - 0.62) / (T_MAOS - 0.62))
        alvo = lerp(livre, a1, w)
        Rm = Rl.to_quaternion().slerp(R1.to_quaternion(), w).to_matrix()
        return alvo, Rm, ('solto' if w < 0.6 else 'gancho'), lerp(polo_baixo, polo_gancho, w)
    if s < T_VIRA0:
        a, Rm = mao_gancho(l); wp = ss((s - 1.20) / 0.30)
        return a, Rm, 'gancho', lerp(polo_gancho, polo_puxa, wp)
    if s < T_VIRA1:
        u = (s - T_VIRA0) / (T_VIRA1 - T_VIRA0)
        a0, R0 = mao_gancho(l); a1, R1 = mao_laje(l, 0.10)
        alvo = curva([a0, a0 + U * 0.06 - F * 0.02, lerp(a0, a1, 0.5) + U * 0.08, a1 + U * 0.04, a1], ss(u))
        Rm = R0.to_quaternion().slerp(R1.to_quaternion(), ss(u)).to_matrix()
        return alvo, Rm, ('gancho' if u < 0.4 else 'laje'), lerp(polo_puxa, polo_laje, ss(u))
    for (t0, t1, f0, f1) in MAOS_LAJE[l]:
        if s < t0:
            a, Rm = mao_laje(l, f0); return a, Rm, 'laje', polo_laje
        if s < t1:
            u = (s - t0) / (t1 - t0); a0, R0 = mao_laje(l, f0)
            if f1 is None:
                a1, R1 = mao_solta(l)
                alvo = curva([a0, a0 + U * 0.09 + fora * 0.03, lerp(a0, a1, 0.5) + fora * 0.10 + U * 0.06, a1], u)
                if (alvo - sh).length > 0.39: alvo = sh + (alvo - sh).normalized() * 0.39
                Rm = R0.to_quaternion().slerp(R1.to_quaternion(), ss(u)).to_matrix()
                return alvo, Rm, ('solto' if u > 0.5 else 'laje'), lerp(polo_laje, sh - U * 0.2 + fora * 0.25 - F * 0.35, ss(u))
            a1, R1 = mao_laje(l, f1)
            alvo = curva([a0, a0 + U * 0.08, lerp(a0, a1, 0.5) + U * 0.10, a1 + U * 0.05, a1], ss(u))
            return alvo, R0, ('laje' if (u < 0.15 or u > 0.85) else 'solto'), polo_laje
    a, Rm = mao_solta(l)
    return a, Rm, 'solto', sh - U * 0.2 + fora * 0.25 - F * 0.35

def dedos(l, modo):
    curl = {'laje': ([0, 0, 0, 0], [0, 5, 5, 0]), 'solto': ([0, 15, 20, 10], [0, 8, 10, 5]), 'gancho': ([0, 0, 0, 0], [0, 10, 10, 5])}[modo]
    for d in ("Index", "Middle", "Ring", "Pinky", "Thumb"):
        for k in (1, 2, 3):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
            pb.rotation_euler = (math.radians((curl[1] if d == "Thumb" else curl[0])[k]), 0, 0)
    upd()
    if modo == 'gancho':
        # cada falange dobra por cima da quina até a ponta encostar no piso da laje (ou na face da parede)
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k in (1, 2, 3):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]
                prox = (lambda: G.matrix_world @ G.pose.bones[f"{l}Hand{d}{k + 1}"].head) if k < 3 else (lambda: G.matrix_world @ G.pose.bones[f"{l}Hand{d}3"].tail)
                ang = 0.0
                while ang < 100:
                    q = prox(); f = (q - O).dot(F)
                    if (f > DW - 0.004 and q.z < ZT + 0.010) or (f > DW + 0.004 and q.z < ZT + 0.014): break
                    ang += 3.0; pb.rotation_euler = (math.radians(ang), 0, 0); upd()
    if modo in ('laje', 'gancho'):
        t1 = G.pose.bones[f"{l}HandThumb1"]; melhor = None
        for a1 in range(-85, 61, 5):
            t1.rotation_euler = (math.radians(a1), 0, 0); upd()
            pts = [G.matrix_world @ G.pose.bones[f"{l}HandThumb{k}"].head for k in (2, 3)] + [G.matrix_world @ G.pose.bones[f"{l}HandThumb3"].tail]
            dentro = any((p - O).dot(F) > DW - 0.004 and p.z < ZT + 0.006 for p in pts)
            zmin = min(p.z for p in pts)
            nota = abs(zmin - (ZT + 0.012)) if modo == 'laje' else -min((DW - (p - O).dot(F)) for p in pts)
            if not dentro and (melhor is None or nota < melhor[0]): melhor = (nota, a1)
        t1.rotation_euler = (math.radians(melhor[1] if melhor else 0), 0, 0); upd()

# ---------------------------------------------------------------- pose de um quadro
ULT = {}; INI = {}; JOELHO_ANT = {}; REG = {}; SUAV = None; LOG = []
REG_LAJE = {}; EXTRA = {}
def tronco(hp, inc, s):
    for b in ("Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"): G.pose.bones[b].matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = hp; setW("Hips", Mh)
    bacia = 0.30 if s < B0 else 0.30 + 0.10 * ss(min(1.0, (s - B0) / 0.5))
    rotW("Hips", Quaternion(EIXO, math.radians(-inc * bacia)))
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-inc * (1 - bacia) / 3)))
    # joelho apoiado: a junta da coxa fica a uma coxa dele (o quadril gira em volta do joelho, sem deslizar)
    pj = pe_estado("Left", s); wj = 0.0
    if pj[0] == 'joelho': wj = 1.0
    elif pj[0] == 'ajoelha': wj = ss(max(0.0, (pj[1] - 0.55) / 0.45))
    elif pj[0] == 'levanta': wj = 1.0 - ss(min(1.0, max(0.0, (pj[1] - 0.4) / 0.25)))
    if wj > 0:
        j = P("LeftUpLeg"); alvo_j = KNEE + (j - KNEE).normalized() * COXA * 0.995
        Mh = Wm("Hips"); Mh.translation = Mh.translation + (alvo_j - j) * wj; setW("Hips", Mh)

def pe_sem_entrar(l, a, p, polo, joelho):
    """empurra o pé para fora da parede / para cima do piso da laje se algum ponto do pé entrar"""
    for _ in range(5):
        q = Quaternion(EIXO, math.radians(-p)); mexe = Vector((0, 0, 0))
        for off in (-ANK_DA_BOLA, -ANK_DA_BOLA + F * 0.05, -ANK_DA_BOLA - F * 0.10, Vector((0, 0, -H_ANK + 0.01))):
            pt = a + q @ off; f = (pt - O).dot(F)
            if pt.z < ZT and f > DW - 0.008: mexe = mexe - F * (f - (DW - 0.008))
            elif pt.z < ZT + 0.008 and f > DW: mexe = mexe + U * (ZT + 0.008 - pt.z)
        if mexe.length < 0.001: break
        a = a + mexe
        if joelho is not None: ik2(l + "UpLeg", l + "Leg", l + "Foot", a, joelho + (joelho - (P(l + "UpLeg") + a) * 0.5) * 2.0)
        else: ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
    return a

def pose(s):
    global KNEE
    fi = round(s * FPS)
    KNEE = KNEE0 - U * KDZ.get(fi, 0.0)
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    hp0 = spline(QUAD, s); inc = spline(INC, s)
    sobe = SUAV[fi] if SUAV is not None else 0.0
    hp = hp0 + U * sobe + EXTRA.get(fi, Vector((0, 0, 0)))
    tronco(hp, inc, s)
    # alcance das mãos apoiadas (1ª passada mede quanto o quadril precisa subir) — só pendurado na quina
    if SUAV is None:
        falta = 0.0
        for l in ("Left", "Right"):
            alvo, _, modo, _ = mao_alvo(l, s)
            if modo == 'gancho' and T_MAOS - 0.05 <= s < T_VIRA0: falta = max(falta, (P(l + "Arm") - alvo).length - 0.395)
        REG[fi] = max(0.0, falta)
        # mãos espalmadas na laje: o quadril fica onde os braços alcançam (vai na direção das mãos, para baixo/frente)
        acum = Vector((0, 0, 0))
        for _ in range(40):
            falta_v = Vector((0, 0, 0)); n = 0
            for l in ("Left", "Right"):
                alvo, _, modo, _ = mao_alvo(l, s)
                if modo == 'laje' and s >= T_VIRA0:
                    dd = alvo - P(l + "Arm")
                    if dd.length > 0.395: falta_v += dd.normalized() * (dd.length - 0.395); n += 1
            if n == 0: break
            passo = falta_v / n
            if passo.length > 0.02: passo = passo.normalized() * 0.02
            acum += passo; tronco(hp + acum, inc, s)
        REG_LAJE[fi] = acum.copy()
    rotW("Neck", Quaternion(EIXO, math.radians(spline(OLHA, s) * 0.6)))
    rotW("Head", Quaternion(EIXO, math.radians(spline(OLHA, s) * 0.4)))
    info = {}
    # ---- pernas
    for l in ("Left", "Right"):
        st = pe_estado(l, s); fora = fora_de(l)
        polo = P(l + "UpLeg") + F * 0.5 + fora * 0.25 + U * 0.2
        p = 0.0; est = "apoio"; joelho = None
        if st[0] == 'chao':
            p = st[1]; a = tornozelo_pitch(bola_chao(l), p)
        elif st[0] == 'parede':
            polo = P(l + "UpLeg") + F * 0.5 + U * 0.45 + fora * 0.25
            p = -70.0; a = tornozelo_parede(l, st[1], p)
            for _ in range(3):
                ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
                p2 = pitch_ok(l, p)
                if abs(p2 - p) < 0.5: break
                p = p2; a = tornozelo_parede(l, st[1], p)
            est = "parede"
        elif st[0] == 'voo':
            a, p = caminho_voo(l, st[1], st[2], hp); est = "voo"
            polo = P(l + "UpLeg") + F * 0.5 + U * 0.35 + fora * 0.25
        elif st[0] in ('ajoelha', 'joelho', 'levanta'):
            if st[0] == 'ajoelha':
                u = st[1]
                if l + "ini" not in INI:
                    kn0 = JOELHO_ANT.get(l, P(l + "Leg")).copy()
                    INI[l + "ini"] = (ULT[l][0].copy(), kn0, (kn0 - P(l + "UpLeg")).normalized(), ULT[l][1])
                a_ini, kn_ini, d0, p_ini = INI[l + "ini"]
                quad = P(l + "UpLeg"); d1 = (KNEE - quad).normalized()
                dk = d0.slerp(d1, ss(u)) + U * (0.35 * math.sin(math.pi * u))
                joelho = quad + dk.normalized() * COXA * 0.995
                c0 = (a_ini - kn_ini).normalized(); cd = c0.slerp(CANELA_DIR, ss(u))
                a = joelho + cd.normalized() * CANELA; p = lerp(p_ini, 25, ss(u)); est = "joelho"
            elif st[0] == 'joelho':
                joelho = KNEE.copy(); a = joelho + CANELA_DIR * CANELA; p = 25.0; est = "apoio_joelho"
            else:
                u = st[1]; a_f = chao_laje(l)
                if l + "lev" not in INI: INI[l + "lev"] = (ULT[l][0].copy(), ULT[l][1])
                a_k, p_k = INI[l + "lev"]
                atras = (-F * 0.90 + U * 0.43).normalized()
                if u < 0.4:
                    joelho = KNEE.copy(); d_ini = (a_k - joelho).normalized()
                    a = joelho + d_ini.slerp(atras, ss(u / 0.4)).normalized() * CANELA
                    p = lerp(p_k, 30, ss(u / 0.4)); est = "joelho"
                else:
                    polo = P(l + "UpLeg") + F * 0.5 + U * 0.15 + fora * 0.05
                    a_b = KNEE + atras * CANELA
                    pts = [a_b, a_b + U * 0.06 + F * 0.12, V(DW + 0.10, SIDE[l], ZT + H_ANK + 0.07), a_f + U * 0.05, a_f]
                    a = curva(pts, ss((u - 0.4) / 0.6)); p = lerp(30, 0, ss(min(1.0, (u - 0.4) / 0.42))); est = "voo"
        elif st[0] == 'sobe':
            u = st[1]; a_ini, p_ini = ULT[l]; a_fim = chao_laje(l)
            polo = lerp(polo, P(l + "UpLeg") + U * 0.6 + F * 0.35, ss(min(1.0, u / 0.35)))
            pts = [a_ini, a_ini - F * 0.10 + U * 0.10, V(DW - 0.12, SIDE[l], ZT + 0.05), V(DW + 0.02, SIDE[l], ZT + 0.14),
                   V(DW + 0.12, SIDE[l], ZT + H_ANK + 0.06), a_fim]
            a = curva(pts, ss(u)); p = lerp(p_ini, 0, ss(u)); est = "voo"
        else:   # 'laje'
            ub = (s - B0) / DUR
            if l == "Right": w = ss(min(1.0, max(0.0, (ub - 0.56) / 0.18))); pv = P(l + "UpLeg") + U * 0.6 + F * 0.35
            else: w = ss(min(1.0, max(0.0, (ub - 0.93) / 0.07))); pv = P(l + "UpLeg") + F * 0.5 + U * 0.15 + fora * 0.05
            polo = lerp(pv, polo, w); a = chao_laje(l)
        if joelho is not None:
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, joelho + (joelho - (P(l + "UpLeg") + a) * 0.5) * 2.0)
        else:
            if l in JOELHO_ANT and st[0] in ('voo', 'sobe'):
                ja = JOELHO_ANT[l]; polo = lerp(polo, ja + (ja - (P(l + "UpLeg") + a) * 0.5), 0.5)
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        if est in ("voo",): p = pitch_ok(l, p, 12, -25)
        elif est in ("joelho", "apoio_joelho"): p = pitch_ok(l, p, 15, -34)
        elif est == "parede": p = pitch_ok(l, p)
        if est != "apoio" or st[0] == 'chao':
            a = pe_sem_entrar(l, a, p, polo, joelho)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if (st[0] == 'chao' and p > 0) or st[0] == 'parede':
            Mt = Wm(l + "ToeBase"); ang = min(p, 30) if st[0] == 'chao' else -20
            Rt = Quaternion(EIXO, math.radians(ang)).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        ULT[l] = (a.copy(), p); JOELHO_ANT[l] = P(l + "Leg")
        info[l] = (st[0], round(p), round(tz_de(l, p)), round((P(l + "Foot") - a).length, 3))
    # ---- braços
    for l in ("Right", "Left"):
        alvo, Rm, modo, polo = mao_alvo(l, s); fora = fora_de(l)
        alto = max(0.0, min(1.0, (alvo.z - P(l + "Arm").z) / 0.3))
        rotW(l + "Shoulder", Quaternion(F, math.radians((14 if l == "Left" else -14) * alto)))
        e = ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        dedos(l, modo)
        info[l + "M"] = (modo, round(e, 3))
    upd()
    return info

# ---------------------------------------------------------------- parede e laje de referência (só para ver no Blender)
for nome in ("laje_escalar_ref",):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
for nome in ("escada_mao_ref", "laje_ref"):
    o = bpy.data.objects.get(nome)
    if o: o.hide_set(True)
bm = bmesh.new()
r = bmesh.ops.create_cube(bm, size=1.0)
bmesh.ops.scale(bm, vec=Vector((3.0, 2.0, H)), verts=r["verts"])
bmesh.ops.translate(bm, vec=O + F * (DW + 1.0) + U * (H / 2), verts=r["verts"])
me = bpy.data.meshes.new("laje_escalar_ref"); bm.to_mesh(me); bm.free()
ob = bpy.data.objects.new("laje_escalar_ref", me); sc.collection.objects.link(ob)
mt = bpy.data.materials.get("ref_parede_laranja") or bpy.data.materials.new("ref_parede_laranja"); mt.diffuse_color = (0.55, 0.12, 0.05, 1)
me.materials.append(mt)

# ---------------------------------------------------------------- passadas
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
def reinicia():
    ULT.clear(); INI.clear(); JOELHO_ANT.clear()
# 1ª passada: quanto o quadril sobe para as mãos alcançarem
REG.clear(); reinicia(); SUAV = None
for i in range(N): pose(i / FPS)
def suaviza(xs, r_max=2, r_med=4, taxa=None):
    dil = [max(xs[max(0, i - r_max):i + r_max + 1]) for i in range(len(xs))]
    if taxa:
        for i in range(1, len(dil)): dil[i] = max(dil[i], dil[i - 1] - taxa)
        for i in range(len(dil) - 2, -1, -1): dil[i] = max(dil[i], dil[i + 1] - taxa)
    out = []
    for i in range(len(xs)):
        jan = dil[max(0, i - r_med):i + r_med + 1]; out.append(sum(jan) / len(jan))
    return [max(o, x) for o, x in zip(out, xs)]
sv = suaviza([REG[i] for i in range(N)], taxa=0.012); sv = suaviza(sv, 0, 3)
SUAV = {i: sv[i] for i in range(N)}
def gauss_v(vs, sig):
    r = int(3 * sig); out = []
    for i in range(len(vs)):
        acc = Vector((0, 0, 0)); pw = 0.0
        for j in range(max(0, i - r), min(len(vs), i + r + 1)):
            w = math.exp(-0.5 * ((j - i) / sig) ** 2); acc += vs[j] * w; pw += w
        out.append(acc / pw)
    return out
ev = gauss_v([REG_LAJE.get(i, Vector((0, 0, 0))) for i in range(N)], 4.0)
EXTRA.clear(); EXTRA.update({i: ev[i] for i in range(N)})
# joelho/coxa contra a parede: mede quanto a malha das pernas entra no muro (abaixo do piso da laje) e empurra o
# quadril para trás exatamente isso (2 rodadas, suave no tempo)
IDX_PERNAS = [v.index for v in MESH.data.vertices if v.groups and any(GRP[max(v.groups, key=lambda x: x.weight).group].startswith(p) for p in ("LeftUpLeg", "LeftLeg", "RightUpLeg", "RightLeg"))]
def entra_parede():
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world; m = 0.0
    for i in IDX_PERNAS:
        w = W @ me.vertices[i].co
        if w.z < ZT - 0.01: m = max(m, (w - O).dot(F) - DW)
    MESH.evaluated_get(dg).to_mesh_clear(); return m
for rodada in range(5):
    reinicia(); dentro = []
    for i in range(N): pose(i / FPS); dentro.append(entra_parede() + 0.005)
    dil = [max(dentro[max(0, i - 2):i + 3]) for i in range(N)]
    empurra = gauss_v([-F * max(0.0, d) for d in dil], 2.0)
    for i in range(N): EXTRA[i] = EXTRA[i] + empurra[i]
    print("rodada", rodada, "maior entrada no muro (cm):", round(max(dentro) * 100, 1))
# 2ª passada: malha do joelho em cima da laje
reinicia(); FOLGA = {}
for i in range(N):
    pose(i / FPS)
    pj = pe_estado("Left", i / FPS)
    if pj[0] == 'joelho' or (pj[0] == 'ajoelha' and pj[1] > 0.8) or (pj[0] == 'levanta' and pj[1] < 0.4):
        fg = folga_joelho()
        if fg < 0.5: FOLGA[i] = fg
if FOLGA:
    ks = sorted(FOLGA); bruto = {i: max(-0.14, min(0.06, FOLGA[i] - 0.002)) for i in ks}
    for i in range(N):
        viz = [bruto[j] for j in ks if abs(j - i) <= 3]
        if viz: KDZ[i] = sum(viz) / len(viz)
    a0, a1 = ks[0], ks[-1]
    for i in range(max(0, a0 - 4), a0): KDZ[i] = KDZ.get(a0, 0) * ss((i - (a0 - 4)) / 4)
    for i in range(a1 + 1, min(N, a1 + 5)): KDZ[i] = KDZ.get(a1, 0) * (1 - ss((i - a1) / 4))
# 3ª passada: grava
reinicia()
for i in range(N):
    info = pose(i / FPS)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    LOG.append(f"{i:3d} E {info['Left']} D {info['Right']} mE {info['LeftM']} mD {info['RightM']} sobe {SUAV[i]:.3f}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print("quadros", N, "| quadril sobe (máx) %.3f" % max(sv), "| joelho folga (cm):", {i: round(FOLGA[i] * 100, 1) for i in sorted(FOLGA)[::4]})
print("\n".join(LOG[::3]))
