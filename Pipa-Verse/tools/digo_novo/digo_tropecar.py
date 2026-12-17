# TROPEÇO DO DIGO (17/10/2026, missão 2.4 "Corre!", opção 1 aprovada pelo Eduardo). Base digo_lib + corrida APROVADA.
# Pesquisa: design/research/biomecanica_tropeco.md (Eng/Winter/Patla 1994: estratégia de abaixamento no fim do balanço;
# FOOSH: mão chega com o cotovelo quase esticado e dobra para absorver; antebraço ~70–75° com o chão).
# 30 fps, 135 quadros (4,5 s). O corpo AVANÇA de verdade (quadril sai da origem e anda para −Y, a frente do Digo).
#  0–27 corrida aprovada (1,9 m/s) segurando a pipa à frente com as duas mãos
#  27   a ponta do pé DIREITO engancha (fim do balanço) → pé posto ali mesmo (abaixamento)
#  27–42 desequilíbrio: tronco gira para a frente, a perna esquerda dá o passo de recuperação curto
#  42–58 o joelho esquerdo cede; mãos tocam o chão em q55, joelho esquerdo em q58 (dedos dobrados, tornozelo perto do neutro)
#  58–76 no chão (mãos, joelho esq., ponta do pé dir. atrás), cotovelos absorvem e seguram
#  76–100 levanta: pé direito à frente (meio ajoelhado), tronco sobe, fica em pé
#  100–122 olha para trás/para cima (a pipa);  122–134 volta ao 1º quadro do digo_parado_APROVADA
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix, Quaternion
import numpy as np

ACAO = globals().get("ACAO", "digo_tropecar")
NQ = 135
NQC = 20; APOIO = 0.38; PASSO = 0.48; LARG = 0.095
V = PASSO / (APOIO * NQC)                       # m por quadro (1,89 m/s)
QTRIP, QMAOS, QJOELHO = 27, 55, 58
DESC = globals().get("DESC", {})               # ajustes medidos (calibração)

preparar()

# ------------------------------------------------------------------ 1º quadro do parado aprovado (final)
R.animation_data_create(); R.animation_data.action = bpy.data.actions["digo_parado_APROVADA"]
sc.frame_set(1); bpy.context.view_layer.update()
IDLE = {pb.name: pb.rotation_quaternion.copy() for pb in PB}
IDLE_LOC = PB["Hips"].location.copy()
IDLE_HIPS = cab("Hips").copy()
IDLE_PE = {L: (cab(f"{L}ToeBase").copy()) for L, _ in LADOS}
R.animation_data.action = None; zera(); bpy.context.view_layer.update()


def suave(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def trilha(keys, q):
    """spline de Hermite (tangentes de Catmull-Rom) sobre [(quadro, valor)]; valor float ou Vector"""
    if q <= keys[0][0]: return keys[0][1]
    if q >= keys[-1][0]: return keys[-1][1]
    for i in range(len(keys) - 1):
        a, va = keys[i]; b, vb = keys[i + 1]
        if a <= q <= b:
            t = (q - a) / (b - a); h = b - a
            def tang(j):
                if j <= 0: return (keys[1][1] - keys[0][1]) * (1.0 / (keys[1][0] - keys[0][0]))
                if j >= len(keys) - 1: return (keys[-1][1] - keys[-2][1]) * (1.0 / (keys[-1][0] - keys[-2][0]))
                return (keys[j + 1][1] - keys[j - 1][1]) * (1.0 / (keys[j + 1][0] - keys[j - 1][0]))
            m0, m1 = tang(i) * h, tang(i + 1) * h
            t2, t3 = t * t, t * t * t
            return va * (2 * t3 - 3 * t2 + 1) + m0 * (t3 - 2 * t2 + t) + vb * (-2 * t3 + 3 * t2) + m1 * (t3 - t2)
    return keys[-1][1]


# ------------------------------------------------------------------ corrida aprovada (com avanço)
def pe_correr(L, fase):
    sx = 1 if L == "Left" else -1; yz = YZ(L)
    a0 = cab_rest(f"{L}Foot"); a0 = Vector((LARG * sx, a0.y, a0.z)); v = yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"))
    if fase < APOIO:
        s = fase / APOIO; dy = -PASSO / 2 + PASSO * s
        pitch = 0.0 if s < 0.55 else 30.0 * ((s - 0.55) / 0.45) ** 1.3
        return (a0 + v + Vector((0, dy, 0))), pitch, True
    s = (fase - APOIO) / (1 - APOIO); e = 0.5 - 0.5 * math.cos(math.pi * s ** 0.8)
    rot30 = yz @ Matrix.Rotation(math.radians(30.0), 3, 'X') @ yz.inverted()
    saida = a0 + v + Vector((0, PASSO / 2, 0)) - rot30 @ v
    chegada = a0 + Vector((0, -PASSO / 2, 0))
    dz = 0.17 * math.sin(math.pi * s) ** 0.8
    return saida.lerp(chegada, e) + Vector((0, 0, dz)), None, False


P0 = {}
for L, sx in LADOS:
    zera(); girar("Hips", QX(6), Vector((0, 0, -0.065 - 0.022 * math.cos(2 * math.pi * 2 * (APOIO - APOIO / 2)))))
    alvo, pitch, _ = pe_correr(L, APOIO - 1e-4); perna(L, alvo, pitch, YZ(L), pela_bola=True, chao_bola=0.045)
    P0[L] = tornozelo_graus(L)
zera()


SOBE = Vector((0, 0, 0.003))   # a corrida aprovada encostava a sola 3 mm abaixo do chão: tudo 3 mm acima (mesmos ângulos)


def avanco(q): return Vector((0, -V * q, 0)) + SOBE


def correr_corpo(q):
    """quadril, coluna, cabeça e pernas da corrida aprovada no quadro q (avançando)"""
    f = (q % NQC) / NQC; w = 2 * math.pi * f; meio_e = APOIO / 2
    dz = -0.065 - 0.022 * math.cos(2 * math.pi * 2 * (f - meio_e))
    apoio = math.sin(w - 2 * math.pi * (meio_e - 0.25))
    yaw_q = -6.0 * math.cos(w); roll_q = -3.0 * apoio
    return dict(f=f, w=w, dz=dz, apoio=apoio, yaw=yaw_q, roll=roll_q)


def pernas_correr(q, so=None):
    f = (q % NQC) / NQC; T = avanco(q)
    for L, sx in LADOS:
        if so and L != so: continue
        fase = f if L == "Left" else (f + 0.5) % 1
        alvo, pitch, no_chao = pe_correr(L, fase); alvo = alvo + T
        if no_chao: perna(L, alvo, pitch, YZ(L), pela_bola=True, chao_bola=0.048)
        else:
            s_ = ((fase - APOIO) / (1 - APOIO))
            perna_livre(L, alvo, P0[L] * (1 - s_) ** 2 - 12.0 * math.sin(math.pi * s_), YZ(L), chao_min=0.048, dedos_deitados=max(0.0, 1 - s_ / 0.35))


# ------------------------------------------------------------------ geometria do chão (calculada no repouso)
def vfoot(L): return YZ(L) @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"))


def tornozelo_de(L, bola, pitch):
    yz = YZ(L); rot = yz @ Matrix.Rotation(math.radians(pitch), 3, 'X') @ yz.inverted()
    return bola - rot @ vfoot(L)


CB = 0.048                                          # bola do pé apoiado (a sola da malha fica 2 mm abaixo do osso no repouso)
TUCK = 114.0                                        # pé esquerdo com os dedos dobrados no chão (calcanhar para cima)
ZJ = DESC.get("zj", 0.032)                          # altura do centro do joelho ajoelhado (calibrada na malha)
LT, LS = LEN["Left"]
# relativo à bola esquerda B_L na origem
A_rel = tornozelo_de("Left", Vector((0.10, 0, CB - 0.009)), TUCK)
sa = (A_rel.z - ZJ) / LS; ca = math.sqrt(max(0.0, 1 - sa * sa))
K_rel = Vector((A_rel.x, A_rel.y - LS * ca, ZJ))                  # joelho à frente do tornozelo
UPL_rel = Vector((K_rel.x, K_rel.y - 0.03, ZJ + math.sqrt(LT * LT - 0.03 ** 2)))   # coxa quase em pé, quadril 3 cm À FRENTE do joelho (o calcanhar fica atrás da nádega, não embaixo)
P_CHAO, C_CHAO = 56.0, 28.0                         # pelve inclinada e curvatura da coluna no chão (ombros ao alcance das mãos)


def hips_de_upleg(L, upl, pitch, yaw=0.0, roll=0.0):
    """posição do Hips para a cabeça do UpLeg ficar em upl com a pelve nessa rotação"""
    off = cab_rest(f"{L}UpLeg") - cab_rest("Hips")
    rot = (QZ(yaw) @ QY(roll) @ QX(pitch)).to_matrix()
    return upl - rot @ off


HG = Vector((0, -(2.90), 0))                                     # quadril no chão (avanço total da queda ≈ 2,9 m)
hips_rel = hips_de_upleg("Left", UPL_rel, P_CHAO)
B_L = Vector((0.10, HG.y - hips_rel.y, CB))
K = K_rel + Vector((0, B_L.y, 0)); A_L = A_rel + Vector((0, B_L.y, 0)); UPL = UPL_rel + Vector((0, B_L.y, 0))
HIPS_G = hips_de_upleg("Left", UPL, P_CHAO, roll=3.0)          # Hips (cabeça do osso) no chão
_dx = Vector((0.015 - HIPS_G.x, 0, 0))                           # quadril no meio (um tiquinho para o lado do joelho)
B_L += _dx; K += _dx; A_L += _dx; UPL += _dx; HIPS_G += _dx
B_LT = B_L + Vector((0, 0, -0.009))   # ajoelhado: a ponta dos dedos dobrados encosta no chão
B_R = Vector((-0.20, HIPS_G.y + 0.56, CB - 0.003)); TUCK_R = 62.0     # ponta do pé direito atrás (perna dobrada, aberta)
F_R = Vector((-0.15, K.y - 0.30, CB))                        # pé direito à frente ao levantar (meio ajoelhado)
# em pé no fim: o parado aprovado deslocado para o pé direito ficar em F_R
D = Vector((F_R.x - IDLE_PE["Right"].x, F_R.y - IDLE_PE["Right"].y, 0))
print(f"chão: bola esq {tuple(round(x,3) for x in B_L)} joelho {tuple(round(x,3) for x in K)} tornozelo {tuple(round(x,3) for x in A_L)} quadril {tuple(round(x,3) for x in HIPS_G)}  D {tuple(round(x,3) for x in D)}")

# ------------------------------------------------------------------ trilhas (depois do tropeço)
H0 = cab_rest("Hips")
hz27 = H0.z + correr_corpo(QTRIP)["dz"]
HIPS_KEYS = [(21, H0 + avanco(21) + Vector((0, 0, correr_corpo(21)["dz"]))), (QTRIP, H0 + avanco(QTRIP) + Vector((0, 0, correr_corpo(QTRIP)["dz"]))),
             (33, Vector((0.004, -2.03, 0.552))), (42, Vector((0.01, -2.40, 0.53))), (50, Vector((0.02, -2.70, 0.44))),
             (QMAOS, HIPS_G + Vector((0, -0.02, 0.016))), (QJOELHO, HIPS_G + Vector((0, 0, 0.012))), (62, HIPS_G), (76, HIPS_G),
             (84, HIPS_G + Vector((0, 0.0, 0.07))), (90, HIPS_G + Vector((-0.01, -0.02, 0.09))), (96, Vector((-0.01, K.y - 0.10, 0.46))),
             (104, IDLE_HIPS + D), (134, IDLE_HIPS + D)]
PITCH_KEYS = [(21, 6.0), (QTRIP, 6.0), (33, 15.0), (42, 28.0), (50, 46.0), (QMAOS, 56.0), (QJOELHO, P_CHAO), (76, P_CHAO), (84, 30.0),
              (90, 16.0), (96, 10.0), (104, 3.0), (134, 0.0)]
CURV_KEYS = [(21, 2.0), (QTRIP, 2.0), (42, 12.0), (QMAOS, 28.0), (QJOELHO, C_CHAO), (76, C_CHAO), (84, 14.0), (96, 4.0), (134, 0.0)]
# olhar: inclinação da cabeça no mundo (+ = para baixo) e giro (+ = esquerda dele)
OLHAR_P = [(0, 2.0), (QTRIP, 3.0), (32, 14.0), (42, 22.0), (QMAOS, 26.0), (76, 30.0), (86, 18.0), (96, 6.0), (104, 2.0),
           (109, -20.0), (120, -20.0), (128, -8.0), (134, 0.0)]
OLHAR_G = [(0, 0.0), (104, 0.0), (109, 30.0), (113, 55.0), (120, 55.0), (128, 15.0), (134, 0.0)]


def hips_pos(q):
    if q <= QTRIP:
        c = correr_corpo(q); return H0 + avanco(q) + Vector((0.012 * c["apoio"], 0, c["dz"]))
    h = trilha(HIPS_KEYS, q)
    if QJOELHO <= q <= 80: h = Vector((h.x, h.y, max(h.z, HIPS_G.z)))     # ajoelhado: o quadril não desce abaixo do que a coxa permite
    return h


# ------------------------------------------------------------------ braços
SEGURA = {"Thumb": (30, 22, 18), "Index": (42, 55, 32), "Middle": (46, 58, 34), "Ring": (50, 58, 34), "Pinky": (52, 58, 34)}
ABERTA = {"Thumb": (6, 4, 4), "Index": (4, 4, 3), "Middle": (4, 4, 3), "Ring": (5, 5, 3), "Pinky": (6, 5, 3)}
SOLTA = {"Thumb": (12, 10, 8), "Index": (18, 20, 12), "Middle": (20, 22, 12), "Ring": (22, 22, 12), "Pinky": (24, 22, 12)}
S2_REST = cab_rest("Spine2")


def peito_mundo():
    bpy.context.view_layer.update()
    Rc = (mw @ PB["Spine2"].matrix).to_3x3().normalized() @ rest_w("Spine2").to_3x3().normalized().inverted()
    return cab("Spine2"), Rc


def segurando_pipa(L):
    """pulso no referencial do peito: pipa segura à frente na altura da barriga, mãos 26 cm uma da outra"""
    sx = 1 if L == "Left" else -1
    c, Rc = peito_mundo()
    return c + Rc @ (Vector((0.13 * sx, -0.30, 1.0)) - S2_REST)


MAOS_Y = {}   # posição das mãos no chão (calibrada no quadro do impacto)


def curvas_mistura(a, b, t): return {k: tuple(x + (y - x) * t for x, y in zip(a[k], b[k])) for k in a}


def bracos(q):
    for L, sx in LADOS:
        polo_seg = Vector((sx * 0.6, 0.35, -0.7))
        polo_chao = Vector((sx * 0.75, 0.55, 0.1))
        if q <= QTRIP + 2:
            p = segurando_pipa(L)
            braco_torcao(L, p, polo_seg, Vector((-sx * 0.15, -0.9, 0.35)), Vector((-sx, 0.0, 0.15)).normalized(), mao_k=0.35)
            dobrar_dedos(L, SEGURA if q <= QTRIP else curvas_mistura(SEGURA, SOLTA, (q - QTRIP) / 2))
        elif q < QMAOS:
            # solta a pipa e estende os braços para a frente e para baixo (proteção); a palma chega com os dedos para cima
            t = suave((q - (QTRIP + 2)) / (QMAOS - QTRIP - 2))
            p0 = segurando_pipa(L)
            c, Rc = peito_mundo()
            meio = c + Rc @ Vector((0.17 * sx, -0.42, -0.30))
            alvo = MAOS_Y[L] + Vector((0, 0, 0.05 * (1 - t)))
            p = (p0.lerp(meio, suave(t / 0.5)) if t < 0.5 else meio.lerp(alvo, suave((t - 0.5) / 0.5)))
            md = Vector((-sx * 0.15, -0.9, 0.35)).lerp(Vector((sx * 0.25, -1.0, 0.25)), t).normalized()
            pl = Vector((-sx, 0.0, 0.15)).lerp(Vector((0, 0.0, -1.0)), t).normalized()
            braco_torcao(L, p, polo_seg.lerp(polo_chao, t).normalized(), md, pl, mao_k=0.35 + 0.65 * suave((t - 0.6) / 0.4))
            dobrar_dedos(L, curvas_mistura(SOLTA, ABERTA, t))
        elif q <= 88:
            bpy.context.view_layer.update(); om = cab(f"{L}Arm"); p = MAOS_Y[L]
            if (p - om).length > ALC: p = om + (p - om).normalized() * ALC      # o ombro subiu além do alcance: a mão sai do chão
            braco_torcao(L, p, polo_chao, Vector((sx * 0.25, -1.0, 0.0)).normalized(), Vector((0, 0.0, -1.0)))
            dobrar_dedos(L, ABERTA)
        # depois de 86 os braços vão para o parado (rotações misturadas em pose())


# ------------------------------------------------------------------ pernas depois do tropeço
VPE = {L: vfoot(L) for L, _ in LADOS}
C_TRIP = {}   # bola do pé direito no enganche


def bola_e_pitch_atual(L):
    bpy.context.view_layer.update()
    b = cab(f"{L}ToeBase"); a = cab(f"{L}Foot"); v = b - a
    yz = YZ(L); v0 = VPE[L]
    ang = math.degrees(math.atan2(v.z, -v.y) - math.atan2(v0.z, -v0.y))   # + = ponta mais para baixo que o repouso
    return b, -ang


def perna_direita(q):
    if q < 24: pernas_correr(q, "Right"); return
    if q < QTRIP:
        pernas_correr(q, "Right")
        b, pit = bola_e_pitch_atual("Right"); t = suave((q - 24) / (QTRIP - 24))
        perna("Right", b.lerp(C_TRIP["b"], t), pit + (C_TRIP["pitch"] - pit) * t, YZ("Right"), pela_bola=True, limite=-20.0)
        return
    if q <= 33:   # ponta presa: pé posto ali (abaixamento)
        perna("Right", C_TRIP["b"], C_TRIP["pitch"] * (1 - suave((q - QTRIP) / 6)), YZ("Right"), pela_bola=True, limite=-20.0); return
    if q <= 46:   # apoiado; o calcanhar sobe enquanto o corpo passa por cima
        perna("Right", C_TRIP["b"], 42.0 * suave((q - 33) / 13), YZ("Right"), pela_bola=True, limite=-18.0); return
    if q < 60:    # sai do chão e desce com a ponta do pé atrás
        s = (q - 46) / 14; ini = tornozelo_de("Right", C_TRIP["b"], 42.0); fim = tornozelo_de("Right", B_R, TUCK_R)
        a = ini.lerp(fim, suave(s)) + Vector((0, 0, 0.07 * math.sin(math.pi * s)))
        if s < 0.85: perna_livre("Right", a, 25.0 * (1 - s), YZ("Right"))
        else: perna("Right", B_R, TUCK_R, YZ("Right"), pela_bola=True, limite=-20.0)
        return
    if q <= 84: perna("Right", B_R, TUCK_R, YZ("Right"), pela_bola=True, limite=-20.0); return
    if q < 94:    # vem para a frente (meio ajoelhado), depois que o tronco já subiu
        s = (q - 84) / 10; ini = tornozelo_de("Right", B_R, TUCK_R); fim = tornozelo_de("Right", F_R, 0.0)
        meio = Vector((F_R.x - 0.10, (ini.y + fim.y) * 0.5, 0.09))     # passa por FORA do corpo (longe da nádega e da outra perna)
        e = suave(s); a = (ini.lerp(meio, e / 0.5) if e < 0.5 else meio.lerp(fim, (e - 0.5) / 0.5))
        if s < 0.85: perna_livre("Right", a, 10.0 * (1 - s), YZ("Right"))
        else: perna("Right", F_R, 0.0, YZ("Right"), pela_bola=True, limite=-20.0)
        return
    perna("Right", F_R, 0.0, YZ("Right"), pela_bola=True, limite=-19.0)


L_SAIDA = {}
POUSO = 28.0          # o pé esquerdo pousa na ponta (queda para a frente: o calcanhar não chega a descer)


def perna_joelho(L, bola, pitch, zk):
    """perna com o pé posto como perna() (bola + calcanhar `pitch`) mas o joelho escolhido no círculo de soluções do IK
    para ficar na altura zk (lado da frente). Usado para ajoelhar: o IK comum sempre levanta o joelho para a frente."""
    yz = YZ(L); vpe = cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"); lat_pe = vpe.cross(Vector((0, 0, 1))).normalized()
    v = yz @ vpe; rot = yz @ Matrix.Rotation(math.radians(pitch), 3, 'X') @ yz.inverted()
    A = bola - rot @ v
    bpy.context.view_layer.update()
    h = cab(f"{L}UpLeg"); a, b = LEN[L]; w = A - h; d = min(w.length, (a + b) * 0.999); u = w.normalized()
    ca = (a * a + d * d - b * b) / (2 * a * d); sa = math.sqrt(max(0.0, 1 - ca * ca))
    c = h + u * (a * ca); r = a * sa
    e1 = FRENTE - u * FRENTE.dot(u); e1.normalize(); e2 = u.cross(e1).normalized()
    melhor = None
    for i in range(-180, 181):
        th = math.radians(i * 0.5)
        pk = c + r * (math.cos(th) * e1 + math.sin(th) * e2)
        custo = (pk.z - zk) ** 2 * 1e4 + 0.002 * abs(th)
        if melhor is None or custo < melhor[0]: melhor = (custo, pk)
    joelho = melhor[1]
    f = (joelho - c).normalized(); lat = u.cross(f).normalized()
    ur = (cab_rest(f"{L}Foot") - cab_rest(f"{L}UpLeg")).normalized(); lat_r = ur.cross(FRENTE).normalized()
    orientar(f"{L}UpLeg", joelho - h, lat_r, lat); orientar(f"{L}Leg", (h + u * d) - joelho, lat_r, lat)
    orientar(f"{L}Foot", rot @ v, lat_pe, rot @ (yz @ lat_pe))
    dedo = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}ToeBase"); lat_d = dedo.cross(Vector((0, 0, 1))).normalized()
    orientar(f"{L}ToeBase", yz @ dedo, lat_d, yz @ lat_d)
    return joelho


def z_joelho_natural(L, bola, pitch):
    perna(L, bola, pitch, YZ(L), pela_bola=True, limite=-40.0); bpy.context.view_layer.update(); return cab(f"{L}Leg").z


def perna_esquerda(q):
    if q <= 28: pernas_correr(q, "Left"); return
    if q < 42:    # passo de recuperação curto
        s = (q - 28) / 14; a = L_SAIDA["a"].lerp(tornozelo_de("Left", B_L, POUSO), suave(s)) + Vector((0, 0, 0.09 * math.sin(math.pi * s)))
        if s < 0.9: perna_livre("Left", a, L_SAIDA["pl"] * (1 - s) ** 2 - 10.0 * math.sin(math.pi * s) + 12.0 * s, YZ("Left"))
        else: perna("Left", B_L, POUSO, YZ("Left"), pela_bola=True, limite=-20.0)
        return
    if q <= 98:   # o joelho cede: calcanhar sobe até os dedos dobrados, joelho no chão em q58; fica até levantar
        if q <= QJOELHO:
            s_ = max(0.0, min(1.0, (q - 42) / (QJOELHO - 3 - 42))); pit = POUSO + (TUCK - POUSO) * (1 - (1 - s_) ** 2.2)   # o calcanhar sobe logo (joelho indo à frente)
        else: pit = TUCK
        bola = B_L.lerp(B_LT, (pit / TUCK) ** 3)
        zn = z_joelho_natural("Left", bola, pit)
        k = suave((q - 48) / (QJOELHO - 48)) * (1 - suave((q - 92) / 6))
        zj = ZJ + 0.011 * (1 - suave((q - 57) / 6))        # o joelho encosta macio (sem entrar no chão no quadro do contato)
        perna_joelho("Left", bola, pit, zn + (zj - zn) * k); return
    # levanta e dá o passo para o lado do pé direito (posição do parado)
    s = suave((q - 98) / 10); fim = IDLE_PE["Left"] + D + Vector((0, 0, CB - 0.045))
    if s < 1.0:
        a = tornozelo_de("Left", B_LT, TUCK).lerp(tornozelo_de("Left", fim, 0.0), s) + Vector((0, 0, 0.06 * math.sin(math.pi * s)))
        if s < 0.85: perna_livre("Left", a, 15.0 * (1 - s), YZ("Left"))
        else: perna("Left", fim, 0.0, YZ("Left"), pela_bola=True, limite=-19.0)
    else: perna("Left", fim, 0.0, YZ("Left"), pela_bola=True, limite=-19.0)


# ------------------------------------------------------------------ pose completa
def corpo(q):
    hp = hips_pos(q)
    if q <= QTRIP:
        c = correr_corpo(q); yaw, roll, pit = c["yaw"], c["roll"], 6.0
        lean = (7, 8, 8); ky = (0.4, -0.4, -1.0)
        girar("Hips", QZ(yaw) @ QY(roll) @ QX(pit), hp - H0)
        for n, k_, l_ in zip(("Spine", "Spine1", "Spine2"), ky, lean): girar(n, QZ(yaw * k_) @ QY(roll * 0.3) @ QX(l_))
        tronco = 8.0
    else:
        w = suave((q - QTRIP) / 6); c = correr_corpo(QTRIP)
        yaw = c["yaw"] * (1 - w); roll = c["roll"] * (1 - w) + 3.0 * suave((q - 45) / 13) * (1 - suave((q - 80) / 12))
        pit = trilha(PITCH_KEYS, q); cv = trilha(CURV_KEYS, q)
        giro_peito = trilha(OLHAR_G, q) * 0.22
        girar("Hips", QZ(yaw) @ QY(roll) @ QX(pit), hp - H0)
        wt = suave((q - 122) / 12) if q > 122 else 0.0
        if wt > 0:     # volta ao parado: o quadril primeiro (as pernas fazem o IK depois, pés parados)
            PB["Hips"].rotation_quaternion = PB["Hips"].rotation_quaternion.slerp(IDLE["Hips"], wt)
            bpy.context.view_layer.update(); atual = cab("Hips"); m = PB["Hips"].matrix.copy()
            m.translation = m.translation + mw.inverted().to_3x3() @ ((IDLE_HIPS + D) - atual); PB["Hips"].matrix = m
        for n, k_ in (("Spine", 0.35), ("Spine1", 0.7), ("Spine2", 1.0)):
            girar(n, QZ(yaw * (1 - k_) + giro_peito * k_) @ QY(roll * 0.3) @ QX(pit + cv * k_))
        tronco = pit + cv
    ol = trilha(OLHAR_P, q); gg = trilha(OLHAR_G, q)
    girar("Neck", QZ(gg * 0.35) @ QX((tronco + ol) * 0.5))
    girar("Head", QZ(gg * 0.75) @ QX(ol))


def pose(q):
    zera()
    corpo(q)
    perna_direita(q); perna_esquerda(q)
    bracos(q)
    # depois de levantar: braços (q86–100) e o corpo todo (q122–134) vão para o 1º quadro do parado aprovado
    bpy.context.view_layer.update()
    wb = suave((q - 88) / 14) if q > 88 else 0.0
    wt = suave((q - 122) / 12) if q > 122 else 0.0
    if wb > 0 or wt > 0:
        if q > 86 and q <= 100 and wb < 1:
            # parte do último braço no chão (q86) para o parado
            pass
        for pb in PB:
            n = pb.name
            braco = any(n.startswith(s) for s in ("LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "RightShoulder", "RightArm", "RightForeArm", "RightHand"))
            k = max(wt, wb if braco else 0.0)
            if k <= 0: continue
            if braco and q > 88:
                pb.rotation_quaternion = BRACO86.get(n, IDLE[n]).slerp(IDLE[n], wb)
                if wt > 0: pb.rotation_quaternion = pb.rotation_quaternion.slerp(IDLE[n], wt)
            elif wt > 0 and n not in ("Hips",) and not any(x in n for x in ("UpLeg", "Leg", "Foot", "ToeBase")):
                pb.rotation_quaternion = pb.rotation_quaternion.slerp(IDLE[n], wt)   # as pernas seguem pelo IK (pés parados)

    bpy.context.view_layer.update()


BRACO86 = {}
ALC = 0.443
LEN_B = (cab_rest("LeftForeArm") - cab_rest("LeftArm")).length + (cab_rest("LeftHand") - cab_rest("LeftForeArm")).length


def preparar_constantes():
    """quadros de referência: enganche (pé direito), saída do pé esquerdo, mãos no chão, braço do q86"""
    zera(); corpo(QTRIP); pernas_correr(QTRIP, "Right")
    b, pit = bola_e_pitch_atual("Right")
    C_TRIP["b"] = Vector((b.x, b.y, CB)); C_TRIP["pitch"] = 34.0
    zera(); corpo(28); pernas_correr(28, "Left"); bpy.context.view_layer.update()
    L_SAIDA["a"] = cab("LeftFoot").copy(); L_SAIDA["pl"] = P0["Left"]
    zera(); corpo(62); bpy.context.view_layer.update()
    zw = DESC.get("pulso_z", 0.089)
    for L, sx in LADOS:
        om = cab(f"{L}Arm"); dz = om.z - zw
        f = math.sqrt(max(0.0, 0.405 ** 2 - 0.05 ** 2 - dz * dz))      # no chão (q62) o cotovelo fica um pouco dobrado (ombro→pulso 40,5 cm)
        MAOS_Y[L] = Vector((om.x + 0.05 * sx, om.y - f, zw))
    pose(88)
    for pb in PB: BRACO86[pb.name] = pb.rotation_quaternion.copy()


preparar_constantes()
print("enganche (bola dir.)", tuple(round(x, 3) for x in C_TRIP["b"]), "mãos", {k: tuple(round(x, 3) for x in v) for k, v in MAOS_Y.items()})

if globals().get("SO_CALIBRAR"):
    for q in (QMAOS, QJOELHO, 66, 76, 84):
        pose(q); bpy.context.view_layer.update()
        txt = []
        for L, sx in LADOS:
            om = cab(f"{L}Arm"); txt.append(f"{L[0]}: ombro z {om.z:.3f} alcance {(MAOS_Y[L] - om).length:.3f} (braço {LEN_B:.3f}) pulso erro {(cab(f'{L}Hand') - MAOS_Y[L]).length*1000:.0f} mm")
        print(q, "quadril", tuple(round(x, 3) for x in cab("Hips")), "joelho E", tuple(round(x, 3) for x in cab("LeftLeg")), " | ".join(txt))
        print("   UpLeg E", tuple(round(x, 3) for x in cab("LeftUpLeg")), "plan", tuple(round(x, 3) for x in UPL), "tornozelo E", tuple(round(x, 3) for x in cab("LeftFoot")), "plan", tuple(round(x, 3) for x in A_L), "graus", round(tornozelo_graus("Left"), 1), "bola", tuple(round(x, 3) for x in cab("LeftToeBase")))
else:
    act = gravar(ACAO, pose, NQ, ciclo=False)
    sc.frame_start, sc.frame_end = 1, NQ
    lo, hi = lei_pe(NQ); print(f"tornozelo: {lo:.0f}° (para cima) a {hi:.0f}° (para baixo)  [lei 20/35]")
    sc.frame_set(NQ); bpy.context.view_layer.update()
    print("quadril no fim", tuple(round(x, 3) for x in cab("Hips")), "deslocamento", tuple(round(x, 3) for x in (cab("Hips") - IDLE_HIPS)))
