# LOTE 4 — MORADORES (17/10/2026): maos_ao_alto, abaixar, susto, sacudir_punho, filmar (celular), desvio_lateral,
# andar_apressado (laço), andar_com_medo (laço). Postura de MORADOR COMUM (pose de pé APROVADA, a mesma do encolher_medo
# aprovado), gesto com corpo vivo (troca de peso, tronco e cabeça acompanhando, ritmo humano).
# Referências GTA IV (referencia/gta4_anim/reacoes_npc.json — fases/poses-chave medidas; curvas NÃO copiadas):
#   ped/handsup (mãos sobem em 10 q, ombros ~106°/abd ~94°, cotovelo ~86°), ped/duck_cower (pelve a 38%, na ponta dos pés,
#   tronco 38°, antebraços sobre a cabeça), misspathos2/startled + amb_shock/shock_a (pulo de susto em 4–7 q, mãos ao peito),
#   amb_shock_events/shake_fist (braço sobe em 10 q: ombro 73–80°, cotovelo 81–88°; sacode; desce em 6 q),
#   avoids/avoid_rf|lf (desvio com passo, tronco p/ trás, cabeça segue a ameaça), move_m_cower/walk (36 q por ciclo, cabeça
#   baixa 21°, cotovelos 124–136°, cabeça varrendo ±20°).
# Escala: nosso morador tem pelve a 0,725 m (GTA 0,917) → distâncias × 0,79.
# Uso: MODO = "<nome>" antes do exec. Calcula com a ação desligada e grava no fim (não salva o .blend).
import bpy, math, json
from mathutils import Vector, Matrix, Quaternion
LIB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_corpo.py"
exec(compile(open(LIB, encoding="utf-8").read(), LIB, "exec"), globals())
LIBB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_braco.py"
exec(compile(open(LIBB, encoding="utf-8").read(), LIBB, "exec"), globals())
MODO = globals()["MODO"]; NOME = MODO
TWO_PI = 2 * math.pi
def ss_(x): return ss(max(0.0, min(1.0, x)))
def sino(fr, c, meia, N=None):
    v = 0.0
    for k in ((-N, 0, N) if N else (0,)):
        d = (fr - c - k) / meia
        if abs(d) < 1: v += 0.5 * (1 + math.cos(math.pi * d))
    return v
def VVc(f, o, u): return Vector((f, o, u))
R_ = "R"                                                    # marcador: valor da pose de pé (braço)

# ---------------------------------------------------------------- pose de pé APROVADA: referências
for pb in G.pose.bones: pb.matrix_basis = FIMB[pb.name].copy()
upd()
MS0 = Wm("Spine2"); MH0 = Wm("Head")
SH0 = {l: P(l + "Arm") for l in ("Left", "Right")}
def comp(l, v): return Vector((v.dot(F), v.dot(fora_de(l)), v.dot(U)))          # (frente, fora, cima)
def desc(l, c): return F * c.x + fora_de(l) * c.y + U * c.z
REP = {}
for l in ("Left", "Right"):
    cot = P(l + "ForeArm"); meio = (P(l + "Arm") + P(l + "Hand")) * 0.5
    REP[l] = dict(alvo=comp(l, P(l + "Hand") - SH0[l]), polo=comp(l, cot + (cot - meio).normalized() * 0.25 - SH0[l]),
                  dedos=comp(l, (PH(l + "HandMiddle1") - PH(l + "Hand")).normalized()),
                  palma=comp(l, (rot_w(l + "Hand") @ MAO[l]["p"]).normalized()))
OLHOS0 = O + F * (-0.02) + U * 1.30                         # olhos (pose de pé), presos à cabeça
OLHOS_L = MH0.inverted() @ OLHOS0
# pé: calcanhar medido na MALHA (ponto de apoio de trás) e tornozelo relativo a ele
vs0, _, fv0, _ = malha()
_pe = [v for i, v in enumerate(vs0) if DONO[i].startswith(("LeftFoot", "LeftToeBase")) and v.z - O.z < 0.012]
X_CALC = min((v - O).dot(F) for v in _pe)                  # x do calcanhar (apoio) na pose de pé
B_X = X_PE + D_BOLA                                         # x da bola (ToeBase) — ponto de giro da ponta
D_HB = B_X - X_CALC                                         # calcanhar -> bola (horizontal)
ANK_DO_CALC = F * (X_PE - X_CALC) + U * g["H_ANK"]          # tornozelo relativo ao ponto de apoio do calcanhar (pé chapado)
LEGLEN = COXA + CANELA
def tornozelo_calc(h, p):                                   # p < 0: ponta p/ cima girando no calcanhar
    return h + Quaternion(EIXO, math.radians(-p)) @ ANK_DO_CALC

# ---------------------------------------------------------------- canais (deltas sobre a pose de pé)
Z = [(0, 0.0), (1, 0.0)]
CH = dict(HF=Z, HL=Z, DZ=Z, QP=Z, QR=Z, QY=Z, COL=Z, LATS=Z, GIRO=Z, CAB=Z, VIRA=Z, INC=Z, OMB_L=Z, OMB_R=Z)
PERNA = {l: dict(f=Z, lat=Z, z=Z, p=None, abre=Z) for l in ("Left", "Right")}
BRACO = {}
CONT = {}
RESP = None                                                 # (início, fim, período, amplitude da coluna em graus)
ANDAR = None
CELULAR = None
FRAME_REF = {"Left": "peito", "Right": "peito"}
N = 60
EXTRA_ALVO = {}
PAREDE_X = None
GARI = None
GUARDA = None
GC_FINAL = False

if MODO == "maos_ao_alto":
    # q0-4 antecipa (cabeça recua, ombros sobem), q4-14 mãos ao alto (rápido, como no GTA), segura respirando com a cabeça
    # olhando para os lados (nervoso), q98-112 abaixa devagar, q112-119 assenta na pose de pé.
    N = 120
    CH["DZ"] = [(0, 0.0), (4, -0.006), (12, -0.012), (98, -0.012), (112, 0.0), (119, 0.0)]
    CH["HF"] = [(0, 0.0), (5, -0.012), (14, -0.008), (98, -0.008), (112, 0.0), (119, 0.0)]
    CH["HL"] = [(0, 0.0), (14, 0.0), (40, 0.012), (70, -0.010), (96, 0.004), (112, 0.0), (119, 0.0)]
    CH["QP"] = [(0, 0.0), (4, 2.0), (14, 1.5), (98, 1.5), (112, 0.0), (119, 0.0)]
    CH["COL"] = [(0, 0.0), (4, 3.0), (14, 2.0), (98, 2.0), (112, 0.0), (119, 0.0)]
    CH["QR"] = [(0, 0.0), (14, 0.0), (40, -1.5), (70, 1.2), (96, -0.4), (112, 0.0), (119, 0.0)]
    CH["LATS"] = [(0, 0.0), (14, 0.0), (40, 1.2), (70, -1.0), (96, 0.3), (112, 0.0), (119, 0.0)]
    CH["CAB"] = [(0, 0.0), (3, 6.0), (10, 2.0), (30, -3.0), (52, 0.0), (75, -4.0), (98, -2.0), (112, 0.0), (119, 0.0)]
    CH["VIRA"] = [(0, 0.0), (14, 0.0), (26, 18.0), (40, 20.0), (50, 4.0), (62, -16.0), (76, -18.0), (88, -2.0), (119, 0.0)]
    CH["INC"] = [(0, 0.0), (26, 3.0), (40, 3.0), (62, -3.0), (76, -3.0), (88, 0.0), (119, 0.0)]
    _om = globals().get("MAA_OMB", 5.0)
    CH["OMB_L"] = CH["OMB_R"] = [(0, 0.0), (4, 3.0), (12, _om), (98, _om), (110, 0.0), (119, 0.0)]
    RESP = (14, 98, 28.0, 1.0)
    for l, s in (("Left", 1.0), ("Right", -1.0)):
        cima = Vector(globals().get("MAA_CIMA", (0.12, 0.15, 0.13)))   # cotovelos baixos e à frente (axila não estica), mãos na altura da cabeça
        BRACO[l] = dict(
            w=[(0, 0.0), (3, 0.0), (11, 1.0), (104, 1.0), (115, 0.0), (119, 0.0)],
            alvo=[(0, R_), (4, R_), (8, VVc(0.16, 0.20, -0.06)), (13, cima + VVc(0.0, 0.0, 0.01)), (16, cima),
                  (40, cima + VVc(0.01, 0.005 * s, -0.008)), (70, cima + VVc(-0.005, -0.004 * s, -0.012)), (98, cima + VVc(0.0, 0.0, -0.01)),
                  (106, VVc(0.14, 0.19, -0.10)), (113, R_), (119, R_)],
            polo=[(0, R_), (4, R_), (9, Vector(globals().get("MAA_POLO", (0.12, 0.40, -0.42)))), (98, Vector(globals().get("MAA_POLO", (0.12, 0.40, -0.42)))), (110, R_), (119, R_)],
            dedos=[(0, R_), (4, R_), (12, VVc(0.10, 0.08, 1.0)), (98, VVc(0.10, 0.08, 1.0)), (110, R_), (119, R_)],
            palma=[(0, R_), (4, R_), (12, VVc(1.0, 0.05, 0.0)), (98, VVc(1.0, 0.05, 0.0)), (110, R_), (119, R_)],
            mao=[(0, 0.0), (5, 0.0), (12, -0.75), (98, -0.65), (110, 0.0), (119, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "abaixar":
    # q0-3 olha a ameaça; q3-13 desce rápido na ponta dos pés com os antebraços sobre a cabeça (cotovelos protegendo o rosto);
    # segura (respira, espia de lado q34-46); q58-76 levanta; q76-89 assenta.
    N = 90
    CH["DZ"] = [(0, 0.0), (3, -0.01), (8, -0.17), (13, -0.290), (20, -0.296), (56, -0.296), (62, -0.27), (70, -0.14), (78, -0.02), (84, 0.0), (89, 0.0)]
    CH["HF"] = [(0, 0.0), (3, 0.0), (13, -0.07), (56, -0.07), (70, -0.04), (82, 0.0), (89, 0.0)]
    CH["HL"] = [(0, 0.0), (13, 0.0), (36, 0.006), (50, -0.004), (60, 0.0), (89, 0.0)]
    CH["QP"] = [(0, 0.0), (3, 2.0), (13, -27.0), (56, -27.0), (66, -22.0), (76, -10.0), (84, -1.0), (89, 0.0)]
    CH["COL"] = [(0, 0.0), (3, 1.0), (13, -20.0), (56, -20.0), (64, -17.0), (76, -6.0), (86, 0.0), (89, 0.0)]
    CH["CAB"] = [(0, 0.0), (2, 6.0), (6, -4.0), (13, -18.0), (34, -18.0), (40, -13.0), (46, -16.0), (56, -18.0), (66, -8.0), (80, 0.0), (89, 0.0)]
    CH["VIRA"] = [(0, 0.0), (2, -22.0), (6, -18.0), (13, 0.0), (32, 0.0), (38, 4.0), (45, 3.0), (50, 0.0), (89, 0.0)]
    CH["GIRO"] = [(0, 0.0), (3, -4.0), (13, 0.0), (89, 0.0)]
    _om = globals().get("AB_OMB", 4.0)
    CH["OMB_L"] = CH["OMB_R"] = [(0, 0.0), (3, 3.0), (12, _om), (60, _om), (76, 1.0), (86, 0.0), (89, 0.0)]
    RESP = (16, 56, 22.0, 1.4)
    for l in ("Left", "Right"):                             # referencial do PEITO (a cabeça espia entre os braços sem levar as mãos)
        prot = Vector(globals().get("AB_PROT", (0.13, 0.07, 0.09)))                       # (rel. ao ombro, no referencial da CABEÇA): punho ao lado/atrás da orelha
        BRACO[l] = dict(
            w=[(0, 0.0), (2, 0.0), (11, 1.0), (62, 1.0), (80, 0.0), (89, 0.0)],
            alvo=[(0, R_), (2, R_), (5, VVc(0.24, 0.13, -0.20)), (8, VVc(0.26, 0.09, 0.0)), (11, prot), (62, prot), (66, VVc(0.26, 0.09, 0.0)), (71, VVc(0.24, 0.13, -0.20)), (79, R_), (89, R_)],
            polo=[(0, R_), (2, R_), (5, VVc(0.20, 0.35, -0.35)), (8, VVc(0.35, 0.14, -0.32)), (62, VVc(0.35, 0.14, -0.32)), (68, VVc(0.20, 0.35, -0.35)), (76, R_), (89, R_)],
            dedos=[(0, R_), (2, R_), (11, VVc(-0.25, -0.15, 0.95)), (62, VVc(-0.25, -0.15, 0.95)), (78, R_), (89, R_)],
            palma=[(0, R_), (2, R_), (11, VVc(0.0, -1.0, -0.15)), (62, VVc(0.0, -1.0, -0.15)), (78, R_), (89, R_)],
            mao=[(0, 0.0), (11, 0.25), (62, 0.25), (80, 0.0), (89, 0.0)])
    for l in ("Left", "Right"):
        PERNA[l] = dict(f=Z, lat=[(0, 0.0), (4, 0.0), (13, 0.065), (60, 0.065), (78, 0.0), (89, 0.0)], z=Z,
                        p=[(0, 0.0), (3, 0.0), (11, 24.0), (60, 24.0), (74, 6.0), (82, 0.0), (89, 0.0)],
                        abre=[(0, 0.0), (4, 0.0), (13, 1.0), (60, 1.0), (80, 0.0), (89, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "susto":
    # q0-2 nada; q2-7 o susto (corpo dá um pulo para trás: ombros sobem, tronco e cabeça recuam e viram para a ameaça, pé D
    # recua um passo curto, mãos sobem à frente do peito com as palmas para fora); q7-20 tenso; q18-30 mão D no peito (alívio),
    # mão E desce; q30-50 solta o ar (ombros caem); q48-56 o pé volta; q50-66 a mão desce; q66-74 assenta.
    N = 75
    CH["DZ"] = [(0, 0.0), (2, 0.0), (5, -0.022), (9, -0.016), (20, -0.012), (34, -0.008), (50, -0.004), (66, 0.0), (74, 0.0)]
    CH["HF"] = [(0, 0.0), (2, 0.0), (6, -0.045), (12, -0.040), (30, -0.030), (48, -0.020), (58, -0.004), (66, 0.0), (74, 0.0)]
    CH["HL"] = [(0, 0.0), (2, 0.0), (7, 0.010), (30, 0.008), (50, 0.004), (66, 0.0), (74, 0.0)]
    CH["QP"] = [(0, 0.0), (2, 0.0), (5, 4.0), (10, 2.0), (30, 0.0), (40, -2.0), (60, 0.0), (74, 0.0)]
    CH["COL"] = [(0, 0.0), (2, 0.0), (5, 6.0), (10, 3.0), (26, 0.0), (36, -2.0), (50, -1.0), (64, 0.0), (74, 0.0)]
    CH["GIRO"] = [(0, 0.0), (2, 0.0), (6, -10.0), (14, -8.0), (30, -3.0), (50, -1.0), (66, 0.0), (74, 0.0)]
    CH["CAB"] = [(0, 0.0), (2, 0.0), (5, 9.0), (10, 5.0), (24, 0.0), (34, -8.0), (44, -4.0), (56, -2.0), (68, 0.0), (74, 0.0)]
    CH["VIRA"] = [(0, 0.0), (2, 0.0), (5, -26.0), (16, -22.0), (30, -10.0), (44, -4.0), (60, 0.0), (74, 0.0)]
    CH["INC"] = [(0, 0.0), (5, 4.0), (20, 2.0), (36, -3.0), (50, 0.0), (74, 0.0)]
    CH["OMB_L"] = CH["OMB_R"] = [(0, 0.0), (2, 0.0), (5, 16.0), (16, 12.0), (30, 5.0), (40, 0.0), (74, 0.0)]
    RESP = (20, 56, 24.0, 1.6)
    PERNA["Right"] = dict(f=[(0, 0.0), (3, 0.0), (8, -0.085), (48, -0.085), (56, 0.0), (74, 0.0)], lat=[(0, 0.0), (3, 0.0), (8, 0.01), (48, 0.01), (56, 0.0), (74, 0.0)],
                          z=[(0, 0.0), (3, 0.0), (5.5, 0.030), (8, 0.0), (48, 0.0), (52, 0.026), (56, 0.0), (74, 0.0)], p=None, abre=Z)
    peito = VVc(0.245, -0.10, -0.15)                       # mão D sobre o peito (palma no esterno), rel. ao ombro D
    BRACO["Right"] = dict(
        w=[(0, 0.0), (2, 0.0), (6, 1.0), (60, 1.0), (68, 0.0), (74, 0.0)],
        alvo=[(0, R_), (2, R_), (6, VVc(0.22, 0.04, -0.07)), (14, VVc(0.21, 0.03, -0.09)), (22, VVc(0.235, -0.04, -0.12)), (28, peito),
              (50, peito + VVc(0.005, 0.0, -0.006)), (55, VVc(0.21, -0.02, -0.19)), (61, VVc(0.14, 0.08, -0.30)), (68, R_), (74, R_)],
        polo=[(0, R_), (2, R_), (6, VVc(-0.05, 0.40, -0.30)), (28, VVc(-0.02, 0.46, -0.30)), (50, VVc(-0.02, 0.46, -0.30)), (64, R_), (74, R_)],
        dedos=[(0, R_), (2, R_), (6, VVc(0.25, 0.10, 1.0)), (16, VVc(0.25, 0.05, 1.0)), (28, VVc(0.0, -0.75, 0.55)), (50, VVc(0.0, -0.75, 0.55)), (62, R_), (74, R_)],
        palma=[(0, R_), (2, R_), (6, VVc(1.0, 0.0, -0.1)), (16, VVc(1.0, 0.0, -0.1)), (28, VVc(-1.0, 0.0, 0.0)), (50, VVc(-1.0, 0.0, 0.0)), (62, R_), (74, R_)],
        mao=[(0, 0.0), (2, 0.0), (6, -0.7), (18, -0.6), (28, 0.05), (50, 0.05), (62, 0.0), (74, 0.0)])
    BRACO["Left"] = dict(
        w=[(0, 0.0), (2, 0.0), (6, 1.0), (24, 1.0), (34, 0.0), (74, 0.0)],
        alvo=[(0, R_), (2, R_), (6, VVc(0.21, 0.05, -0.10)), (16, VVc(0.20, 0.05, -0.13)), (26, VVc(0.12, 0.10, -0.28)), (34, R_), (74, R_)],
        polo=[(0, R_), (2, R_), (6, VVc(-0.05, 0.40, -0.30)), (20, VVc(-0.05, 0.40, -0.30)), (32, R_), (74, R_)],
        dedos=[(0, R_), (2, R_), (6, VVc(0.25, 0.10, 1.0)), (18, VVc(0.25, 0.10, 1.0)), (30, R_), (74, R_)],
        palma=[(0, R_), (2, R_), (6, VVc(1.0, 0.0, -0.1)), (18, VVc(1.0, 0.0, -0.1)), (30, R_), (74, R_)],
        mao=[(0, 0.0), (2, 0.0), (6, -0.7), (18, -0.6), (30, 0.0), (74, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, 3), (8, 48), (56, N - 1)]}

elif MODO == "sacudir_punho":
    # q0-4 o peso vai à frente e a cabeça avança; q4-14 o punho D sobe (ao lado da cabeça, cotovelo dobrado); sacode 4 vezes
    # (q14-62, cada sacudida empurra o punho à frente e o tronco acompanha, força caindo), q62-76 desce, q76-89 assenta.
    N = 90
    SAC = [(18, 1.0), (29, 0.95), (40, 0.85), (52, 0.70)]   # (pico, força) — ritmo de gente (~0,37 s), não de máquina
    def pump(fr):
        v = 0.0
        for c, a in SAC:
            x = fr - c
            if -5 <= x < 0: v += a * ss_((x + 5) / 5.0)
            elif 0 <= x < 6: v += a * (1 - ss_(x / 6.0))
        return v
    CH["DZ"] = [(0, 0.0), (4, -0.006), (14, -0.010), (62, -0.010), (76, 0.0), (89, 0.0)]
    CH["HF"] = [(0, 0.0), (4, 0.015), (14, 0.020), (62, 0.018), (76, 0.0), (89, 0.0)]
    CH["HL"] = [(0, 0.0), (4, 0.006), (14, 0.010), (62, 0.008), (76, 0.0), (89, 0.0)]
    CH["QP"] = [(0, 0.0), (4, -2.0), (14, -3.0), (62, -3.0), (76, 0.0), (89, 0.0)]
    CH["COL"] = [(0, 0.0), (4, -2.0), (14, -3.0), (62, -3.0), (76, 0.0), (89, 0.0)]
    CH["GIRO"] = [(0, 0.0), (4, 3.0), (14, 8.0), (62, 7.0), (76, 0.0), (89, 0.0)]
    CH["LATS"] = [(0, 0.0), (14, 2.0), (62, 2.0), (76, 0.0), (89, 0.0)]
    CH["CAB"] = [(0, 0.0), (4, -5.0), (14, -3.0), (62, -3.0), (76, 0.0), (89, 0.0)]
    CH["VIRA"] = [(0, 0.0), (4, -4.0), (14, -6.0), (62, -6.0), (76, 0.0), (89, 0.0)]
    CH["OMB_R"] = [(0, 0.0), (6, 4.0), (14, 8.0), (62, 8.0), (74, 0.0), (89, 0.0)]
    CH["OMB_L"] = [(0, 0.0), (14, 2.0), (62, 2.0), (76, 0.0), (89, 0.0)]
    EXTRA = dict(pump=pump)
    alto = VVc(0.15, 0.12, 0.10)
    BRACO["Right"] = dict(
        w=[(0, 0.0), (3, 0.0), (12, 1.0), (68, 1.0), (80, 0.0), (89, 0.0)],
        alvo=[(0, R_), (3, R_), (8, VVc(0.17, 0.10, -0.06)), (13, alto), (62, alto), (68, VVc(0.17, 0.12, -0.04)), (78, R_), (89, R_)],
        polo=[(0, R_), (3, R_), (9, VVc(0.10, 0.45, -0.25)), (62, VVc(0.10, 0.45, -0.25)), (74, R_), (89, R_)],
        dedos=[(0, R_), (3, R_), (12, VVc(0.15, 0.0, 1.0)), (62, VVc(0.15, 0.0, 1.0)), (74, R_), (89, R_)],
        palma=[(0, R_), (3, R_), (12, VVc(-0.25, -1.0, 0.0)), (62, VVc(-0.25, -1.0, 0.0)), (74, R_), (89, R_)],
        mao=[(0, 0.0), (3, 0.0), (11, 0.85), (64, 0.85), (76, 0.0), (89, 0.0)])
    BRACO["Left"] = dict(
        w=[(0, 0.0), (4, 0.0), (14, 1.0), (62, 1.0), (76, 0.0), (89, 0.0)],
        alvo=[(0, R_), (4, R_), (14, VVc(0.10, 0.12, -0.33)), (62, VVc(0.10, 0.12, -0.33)), (76, R_), (89, R_)],
        polo=[(0, R_), (89, R_)], dedos=[(0, R_), (89, R_)], palma=[(0, R_), (89, R_)],
        mao=[(0, 0.0), (4, 0.0), (14, 0.35), (62, 0.35), (76, 0.0), (89, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "filmar":
    # LAÇO 150 q (5 s): celular em pé na mão D, na altura do queixo, tela para os olhos (pegada APROVADA do gesto_celular);
    # acompanha a cena girando o tronco devagar (panorâmica), troca o peso 1× por laço, olha por cima do celular 1× e volta.
    N = 150
    def per(k=1, fase=0.0): return lambda fr: math.sin(TWO_PI * (k * fr / N + fase))
    CELULAR = dict(frente=0.16, baixo=0.05, lado=0.035)      # lote 5: celular RETO (retrato, prumo), tela de frente para os olhos
    EXTRA = dict(pan=per(1, 0.0), peso=per(1, 0.3))
    RESP = ("laco", 0, N, 37.5, 1.0)
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "desvio_lateral":
    # q0-3 vira a cabeça para a ameaça (frente-direita); q3-12 passo rápido do pé E para a esquerda, o corpo vai junto e
    # inclina para longe, mãos sobem à frente do peito; q12-20 o pé D fecha; q20-45 a cabeça e o tronco acompanham a coisa
    # passando (direita → esquerda); q45-59 relaxa e assenta na pose de pé, 0,27 m à esquerda.
    N = 60
    DL = 0.27
    CH["HL"] = [(0, 0.0), (3, -0.012), (8, 0.13), (13, 0.20), (20, DL), (59, DL)]
    CH["HF"] = [(0, 0.0), (3, 0.0), (10, -0.035), (20, -0.03), (40, -0.015), (52, 0.0), (59, 0.0)]
    CH["DZ"] = [(0, 0.0), (3, -0.012), (9, -0.024), (14, -0.022), (20, -0.016), (40, -0.008), (52, 0.0), (59, 0.0)]
    CH["QR"] = [(0, 0.0), (3, -1.5), (9, 4.0), (16, 2.0), (26, 0.0), (59, 0.0)]
    CH["LATS"] = [(0, 0.0), (3, -1.0), (9, 6.0), (16, 4.0), (28, 1.0), (40, 0.0), (59, 0.0)]
    CH["QP"] = [(0, 0.0), (3, 0.0), (9, 4.0), (20, 2.0), (40, 0.0), (59, 0.0)]
    CH["COL"] = [(0, 0.0), (3, 0.0), (9, 5.0), (20, 3.0), (40, 0.0), (59, 0.0)]
    CH["GIRO"] = [(0, 0.0), (3, -6.0), (10, -14.0), (22, -10.0), (34, 4.0), (44, 6.0), (54, 0.0), (59, 0.0)]
    CH["CAB"] = [(0, 0.0), (3, 4.0), (10, 6.0), (24, 0.0), (40, -2.0), (54, 0.0), (59, 0.0)]
    CH["VIRA"] = [(0, 0.0), (3, -30.0), (12, -32.0), (22, -24.0), (32, 6.0), (42, 26.0), (50, 12.0), (59, 0.0)]
    CH["OMB_L"] = CH["OMB_R"] = [(0, 0.0), (3, 6.0), (9, 12.0), (24, 8.0), (40, 2.0), (50, 0.0), (59, 0.0)]
    PERNA["Left"] = dict(f=[(0, 0.0), (4, 0.0), (11, -0.03), (59, -0.03)], lat=Z, desl=[(0, 0.0), (4, 0.0), (11, DL), (59, DL)],
                         z=[(0, 0.0), (4, 0.0), (7.5, 0.055), (11, 0.0), (59, 0.0)], p=None, abre=Z)
    PERNA["Right"] = dict(f=[(0, 0.0), (12, 0.0), (19, -0.03), (59, -0.03)], lat=Z, desl=[(0, 0.0), (12, 0.0), (19, DL), (59, DL)],
                          z=[(0, 0.0), (12, 0.0), (15.5, 0.040), (19, 0.0), (59, 0.0)], p=None, abre=Z)
    for l, k in (("Right", 1.0), ("Left", 0.8)):
        BRACO[l] = dict(
            w=[(0, 0.0), (3, 0.0), (9, 1.0), (36, 1.0), (50, 0.0), (59, 0.0)],
            alvo=[(0, R_), (3, R_), (9, VVc(0.20, 0.06 if l == "Right" else 0.02, -0.12 if l == "Right" else -0.17)),
                  (24, VVc(0.19, 0.06 if l == "Right" else 0.03, -0.15 if l == "Right" else -0.20)), (40, VVc(0.10, 0.10, -0.28)), (50, R_), (59, R_)],
            polo=[(0, R_), (3, R_), (9, VVc(-0.05, 0.40, -0.30)), (30, VVc(-0.05, 0.40, -0.30)), (46, R_), (59, R_)],
            dedos=[(0, R_), (3, R_), (9, VVc(0.25, 0.10, 1.0)), (30, VVc(0.25, 0.10, 1.0)), (46, R_), (59, R_)],
            palma=[(0, R_), (3, R_), (9, VVc(1.0, -0.2 if l == "Right" else 0.0, -0.1)), (30, VVc(1.0, 0.0, -0.1)), (46, R_), (59, R_)],
            mao=[(0, 0.0), (3, 0.0), (9, -0.6), (30, -0.5), (46, 0.0), (59, 0.0)])
    CONT = {"LeftPe": [(0, 4), (11, N - 1)], "RightPe": [(0, 12), (19, N - 1)]}

elif MODO == "olhar_ferido":
    # para, dá um passo curto na direção de alguém caído à frente (~1 m), curva tronco e cabeça para olhar, cabeça inclinada
    # (preocupação), mãos meio estendidas; olha um lado e outro; volta à pose de pé.
    N = 120
    CH["HF"] = [(0, 0.0), (6, 0.0), (16, 0.04), (100, 0.04), (112, 0.0), (119, 0.0)]
    CH["DZ"] = [(0, 0.0), (16, -0.02), (100, -0.02), (112, 0.0), (119, 0.0)]
    CH["HL"] = [(0, 0.0), (16, -0.006), (60, 0.006), (100, -0.004), (112, 0.0), (119, 0.0)]
    CH["QP"] = [(0, 0.0), (16, -12.0), (60, -14.0), (100, -12.0), (112, 0.0), (119, 0.0)]
    CH["COL"] = [(0, 0.0), (16, -12.0), (60, -15.0), (100, -12.0), (112, 0.0), (119, 0.0)]
    CH["CAB"] = [(0, 0.0), (6, -6.0), (18, -28.0), (60, -30.0), (100, -28.0), (112, 0.0), (119, 0.0)]
    CH["VIRA"] = [(0, 0.0), (30, 0.0), (42, 7.0), (60, -6.0), (80, 3.0), (100, 0.0), (119, 0.0)]
    CH["INC"] = [(0, 0.0), (18, 7.0), (100, 7.0), (112, 0.0), (119, 0.0)]
    RESP = (16, 100, 26.0, 1.2)
    PERNA["Right"] = dict(f=[(0, 0.0), (4, 0.0), (14, 0.12), (100, 0.12), (110, 0.0), (119, 0.0)], lat=Z,
                          z=[(0, 0.0), (4, 0.0), (9, 0.03), (14, 0.0), (100, 0.0), (105, 0.03), (110, 0.0), (119, 0.0)], p=None, abre=Z)
    for l, a_ in (("Right", VVc(0.17, 0.06, -0.28)), ("Left", VVc(0.12, 0.08, -0.31))):
        BRACO[l] = dict(w=[(0, 0.0), (8, 0.0), (20, 1.0), (96, 1.0), (110, 0.0), (119, 0.0)],
                        alvo=[(0, R_), (8, R_), (20, a_), (96, a_ + VVc(0.01, 0.0, 0.0)), (110, R_), (119, R_)],
                        polo=[(0, R_), (8, R_), (18, VVc(-0.05, 0.40, -0.30)), (96, VVc(-0.05, 0.40, -0.30)), (108, R_), (119, R_)],
                        dedos=[(0, R_), (8, R_), (20, VVc(0.6, 0.1, -0.8)), (96, VVc(0.6, 0.1, -0.8)), (108, R_), (119, R_)],
                        palma=[(0, R_), (8, R_), (20, VVc(0.1, -0.2, -1.0)), (96, VVc(0.1, -0.2, -1.0)), (108, R_), (119, R_)],
                        mao=[(0, 0.0), (8, 0.0), (20, 0.15), (96, 0.15), (108, 0.0), (119, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, 4), (14, 100), (110, N - 1)]}

elif MODO == "ajudar":
    # passo à frente com o pé D, agacha ao lado de alguém caído e estende a mão D (palma para dentro, pegada de aperto de mão);
    # segura, fecha a mão e puxa (tronco recua, quadril sobe), solta e volta à pose de pé.
    N = 120
    CH["DZ"] = [(0, 0.0), (14, -0.03), (30, -0.13), (74, -0.13), (92, -0.06), (104, -0.02), (112, 0.0), (119, 0.0)]
    CH["HF"] = [(0, 0.0), (14, 0.08), (30, 0.06), (74, 0.06), (92, 0.05), (104, 0.02), (112, 0.0), (119, 0.0)]
    CH["QP"] = [(0, 0.0), (14, -6.0), (30, -28.0), (74, -28.0), (84, -18.0), (96, -6.0), (112, 0.0), (119, 0.0)]
    CH["COL"] = [(0, 0.0), (30, -14.0), (74, -14.0), (84, -8.0), (96, -3.0), (112, 0.0), (119, 0.0)]
    CH["CAB"] = [(0, 0.0), (14, -14.0), (30, -12.0), (74, -10.0), (90, -4.0), (112, 0.0), (119, 0.0)]
    CH["GIRO"] = [(0, 0.0), (30, -6.0), (74, -6.0), (100, 0.0), (119, 0.0)]
    RESP = (32, 72, 20.0, 1.0)
    PERNA["Right"] = dict(f=[(0, 0.0), (4, 0.0), (14, 0.24), (102, 0.24), (112, 0.0), (119, 0.0)], lat=Z,
                          z=[(0, 0.0), (4, 0.0), (9, 0.04), (14, 0.0), (102, 0.0), (107, 0.04), (112, 0.0), (119, 0.0)], p=None,
                          abre=[(0, 0.0), (14, 0.0), (30, 1.0), (80, 1.0), (100, 0.0), (119, 0.0)])
    PERNA["Left"] = dict(f=Z, lat=Z, z=Z, p=None, abre=[(0, 0.0), (14, 0.0), (30, 1.0), (80, 1.0), (100, 0.0), (119, 0.0)])
    BRACO["Right"] = dict(w=[(0, 0.0), (16, 0.0), (32, 1.0), (96, 1.0), (110, 0.0), (119, 0.0)],
                          alvo=[(0, R_), (16, R_), (32, VVc(0.34, 0.02, -0.24)), (70, VVc(0.35, 0.02, -0.25)), (84, VVc(0.28, 0.04, -0.22)), (96, VVc(0.18, 0.08, -0.30)), (110, R_), (119, R_)],
                          polo=[(0, R_), (16, R_), (30, VVc(0.0, 0.40, -0.35)), (96, VVc(0.0, 0.40, -0.35)), (110, R_), (119, R_)],
                          dedos=[(0, R_), (16, R_), (32, VVc(1.0, 0.0, -0.35)), (96, VVc(1.0, 0.0, -0.35)), (108, R_), (119, R_)],
                          palma=[(0, R_), (16, R_), (32, VVc(0.0, -1.0, 0.0)), (96, VVc(0.0, -1.0, 0.0)), (108, R_), (119, R_)],
                          mao=[(0, 0.0), (16, 0.0), (30, 0.15), (72, 0.15), (80, 0.6), (92, 0.6), (104, 0.0), (119, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, 4), (14, 102), (112, N - 1)]}

elif MODO == "idle_raro_coçar":
    # ergue o antebraço D à frente da barriga, olha e coça com a mão E (3 coçadas lentas, ~2 Hz), e volta. Braço não sobe.
    N = 90
    CH["CAB"] = [(0, 0.0), (10, -16.0), (70, -16.0), (84, 0.0), (89, 0.0)]
    CH["VIRA"] = [(0, 0.0), (10, -10.0), (70, -10.0), (84, 0.0), (89, 0.0)]
    CH["HL"] = [(0, 0.0), (12, 0.008), (70, 0.008), (84, 0.0), (89, 0.0)]
    CH["QR"] = [(0, 0.0), (12, -1.0), (70, -1.0), (84, 0.0), (89, 0.0)]
    CH["COL"] = [(0, 0.0), (12, -3.0), (70, -3.0), (84, 0.0), (89, 0.0)]
    braD = VVc(0.27, 0.02, -0.30)
    BRACO["Right"] = dict(w=[(0, 0.0), (2, 0.0), (16, 1.0), (72, 1.0), (86, 0.0), (89, 0.0)],
                          alvo=[(0, R_), (2, R_), (16, braD), (72, braD), (86, R_), (89, R_)],
                          polo=[(0, R_), (2, R_), (14, VVc(-0.20, 0.30, -0.35)), (72, VVc(-0.20, 0.30, -0.35)), (86, R_), (89, R_)],
                          dedos=[(0, R_), (2, R_), (16, VVc(1.0, 0.0, -0.1)), (72, VVc(1.0, 0.0, -0.1)), (86, R_), (89, R_)],
                          palma=[(0, R_), (2, R_), (16, VVc(0.0, -0.3, 1.0)), (72, VVc(0.0, -0.3, 1.0)), (86, R_), (89, R_)],
                          mao=[(0, 0.0), (16, 0.2), (72, 0.2), (86, 0.0), (89, 0.0)])
    braE = Vector(globals().get("CO_BRAE", (0.21, -0.19, -0.215)))
    def coca(fr):
        if fr < 28 or fr > 64: return 0.0
        return ss_((fr - 28) / 5.0) * ss_((64 - fr) / 5.0) * math.sin(TWO_PI * (fr - 28) / 12.0)
    EXTRA_ALVO = {"Left": lambda fr: VVc(0.012 * coca(fr), 0.0, 0.0)}
    BRACO["Left"] = dict(w=[(0, 0.0), (8, 0.0), (24, 1.0), (68, 1.0), (82, 0.0), (89, 0.0)],
                         alvo=[(0, R_), (8, R_), (16, VVc(0.27, -0.02, -0.27)), (24, braE), (68, braE), (75, VVc(0.27, -0.02, -0.27)), (82, R_), (89, R_)],
                         polo=[(0, R_), (8, R_), (18, VVc(-0.10, 0.40, -0.30)), (68, VVc(-0.10, 0.40, -0.30)), (82, R_), (89, R_)],
                         dedos=[(0, R_), (8, R_), (24, VVc(0.1, -0.8, -0.5)), (68, VVc(0.1, -0.8, -0.5)), (82, R_), (89, R_)],
                         palma=[(0, R_), (8, R_), (24, VVc(0.0, 0.0, -1.0)), (68, VVc(0.0, 0.0, -1.0)), (82, R_), (89, R_)],
                         mao=[(0, 0.0), (24, 0.45), (68, 0.45), (82, 0.0), (89, 0.0)], afastar=(16, 76, "frente"))
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "idle_raro_alongar":
    # espreguiçar curto: punhos sobem ao lado dos ombros, cotovelos para trás, peito abre, cabeça vai para trás (bocejo), solta.
    N = 100
    for l in ("Left", "Right"):
        BRACO[l] = dict(w=[(0, 0.0), (6, 0.0), (22, 1.0), (66, 1.0), (84, 0.0), (99, 0.0)],
                        alvo=[(0, R_), (6, R_), (14, VVc(0.13, 0.16, -0.18)), (22, VVc(0.08, 0.17, 0.02)), (50, VVc(0.07, 0.18, 0.03)), (66, VVc(0.08, 0.17, 0.02)), (76, VVc(0.08, 0.16, -0.20)), (84, R_), (99, R_)],
                        polo=[(0, R_), (6, R_), (20, VVc(-0.18, 0.42, -0.28)), (66, VVc(-0.18, 0.42, -0.28)), (80, R_), (99, R_)],
                        dedos=[(0, R_), (6, R_), (22, VVc(0.0, 0.0, 1.0)), (66, VVc(0.0, 0.0, 1.0)), (80, R_), (99, R_)],
                        palma=[(0, R_), (6, R_), (22, VVc(1.0, -0.2, 0.0)), (66, VVc(1.0, -0.2, 0.0)), (80, R_), (99, R_)],
                        mao=[(0, 0.0), (8, 0.0), (22, 0.7), (66, 0.7), (82, 0.0), (99, 0.0)])
    CH["COL"] = [(0, 0.0), (8, -2.0), (22, 9.0), (50, 11.0), (66, 9.0), (84, 0.0), (99, 0.0)]
    CH["QP"] = [(0, 0.0), (22, 3.0), (66, 3.0), (84, 0.0), (99, 0.0)]
    CH["CAB"] = [(0, 0.0), (8, -3.0), (22, 14.0), (50, 16.0), (66, 12.0), (84, 0.0), (99, 0.0)]
    CH["INC"] = [(0, 0.0), (30, 0.0), (44, 6.0), (56, -4.0), (66, 0.0), (99, 0.0)]
    CH["DZ"] = [(0, 0.0), (22, 0.004), (66, 0.004), (84, 0.0), (99, 0.0)]
    CH["OMB_L"] = CH["OMB_R"] = [(0, 0.0), (22, 6.0), (66, 6.0), (84, 0.0), (99, 0.0)]
    RESP = (20, 70, 34.0, 2.2)
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "fumar":
    # LAÇO 150 q: cigarro na mão D em pinça na altura da cintura; leva à boca (q40-58), traga (q58-78, peito enche), baixa
    # (q78-98) e solta a fumaça (cabeça sobe um pouco, peito esvazia); volta a esperar. Pinça nunca dentro do lábio (≥1 cm).
    N = 150
    cint = VVc(0.17, 0.10, -0.30); boca = Vector(globals().get("FU_BOCA", (0.225, -0.07, 0.03)))
    BRACO["Right"] = dict(w=[(0, 1.0), (149, 1.0)],
                          alvo=[(0, cint), (38, cint), (48, VVc(0.22, 0.02, -0.10)), (58, boca), (76, boca), (86, VVc(0.22, 0.03, -0.12)), (98, cint), (149, cint)],
                          polo=[(0, VVc(-0.10, 0.35, -0.35)), (38, VVc(-0.10, 0.35, -0.35)), (56, VVc(0.05, 0.30, -0.45)), (78, VVc(0.05, 0.30, -0.45)), (98, VVc(-0.10, 0.35, -0.35)), (149, VVc(-0.10, 0.35, -0.35))],
                          dedos=[(0, VVc(0.8, -0.3, 0.4)), (38, VVc(0.8, -0.3, 0.4)), (58, VVc(0.2, -0.75, 0.6)), (76, VVc(0.2, -0.75, 0.6)), (98, VVc(0.8, -0.3, 0.4)), (149, VVc(0.8, -0.3, 0.4))],
                          palma=[(0, VVc(0.0, -0.4, -0.9)), (38, VVc(0.0, -0.4, -0.9)), (58, VVc(-0.9, -0.2, -0.3)), (76, VVc(-0.9, -0.2, -0.3)), (98, VVc(0.0, -0.4, -0.9)), (149, VVc(0.0, -0.4, -0.9))],
                          mao=[(0, 0.0), (149, 0.0)], forma="pinca")
    CH["CAB"] = [(0, 0.0), (40, 0.0), (58, -4.0), (78, -4.0), (92, 7.0), (112, 4.0), (130, 0.0), (149, 0.0)]
    CH["VIRA"] = [(0, 0.0), (20, 10.0), (36, 4.0), (60, 0.0), (100, 0.0), (120, -10.0), (140, -4.0), (149, 0.0)]
    CH["COL"] = [(0, 0.0), (58, 0.0), (74, 2.5), (92, -1.5), (112, 0.0), (149, 0.0)]
    CH["OMB_R"] = [(0, 0.0), (58, 3.0), (74, 4.0), (92, 0.0), (149, 0.0)]
    CH["OMB_L"] = [(0, 0.0), (58, 0.0), (74, 3.0), (92, 0.0), (149, 0.0)]
    CH["HL"] = [(0, 0.0), (40, 0.008), (110, -0.008), (149, 0.0)]
    CH["QR"] = [(0, 0.0), (40, -1.0), (110, 1.0), (149, 0.0)]
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "encostado":
    # LAÇO 180 q: costas numa parede imaginária a 0,25 m atrás do calcanhar (costas/nádegas encostam na MALHA), peso na perna D,
    # joelho E solto, braços cruzados (antebraço E por cima), olha em volta devagar.
    N = 120
    PAREDE_X = X_CALC - 0.25
    def per_(k=1, fase=0.0): return lambda fr: math.sin(TWO_PI * (k * fr / N + fase))
    _o = per_(1, 0.0); _p = per_(1, 0.25)
    CH["QP"] = [(0, 7.0), (1, 7.0)]
    CH["COL"] = [(0, 2.0), (1, 2.0)]
    CH["HL"] = [(0, -0.018), (1, -0.018)]
    CH["QR"] = [(0, 2.0), (1, 2.0)]
    CH["DZ"] = [(0, -0.012), (1, -0.012)]
    EXTRA = dict(olhar=_o, peso=_p)
    PERNA["Left"] = dict(f=[(0, 0.05), (1, 0.05)], lat=[(0, 0.02), (1, 0.02)], z=Z, p=None, abre=Z)
    # braços soltos (sem cruzar): ficam na pose de pé, presos ao tronco encostado
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "carteiro":
    # tira uma carta da bolsa lateral (quadril D, um pouco atrás) e põe na caixa de correio à frente, a ~1,1 m de altura:
    # olha a bolsa, pinça a carta, ergue, passo curto à frente, empurra na fenda, solta, volta.
    N = 120
    bolsa = VVc(-0.04, 0.17, -0.37); fenda = Vector(globals().get("CA_FENDA", (0.27, 0.0, 0.01)))
    BRACO["Right"] = dict(w=[(0, 0.0), (6, 0.0), (18, 1.0), (92, 1.0), (104, 0.0), (119, 0.0)],
                          alvo=[(0, R_), (6, R_), (18, bolsa), (28, bolsa + VVc(0.0, 0.0, 0.02)), (40, VVc(0.20, 0.08, -0.16)), (56, fenda), (64, fenda + VVc(0.045, 0.0, 0.0)), (70, fenda + VVc(0.045, 0.0, 0.0)), (78, VVc(0.22, 0.04, -0.06)), (96, VVc(0.10, 0.11, -0.30)), (104, R_), (119, R_)],
                          polo=[(0, R_), (6, R_), (16, VVc(-0.30, 0.35, -0.25)), (28, VVc(-0.30, 0.35, -0.25)), (44, VVc(0.0, 0.40, -0.40)), (78, VVc(0.0, 0.40, -0.40)), (96, R_), (119, R_)],
                          dedos=[(0, R_), (6, R_), (18, VVc(0.0, 0.1, -1.0)), (28, VVc(0.0, 0.1, -1.0)), (50, VVc(1.0, -0.1, 0.0)), (70, VVc(1.0, -0.1, 0.0)), (90, R_), (119, R_)],
                          palma=[(0, R_), (6, R_), (18, VVc(0.0, -1.0, 0.0)), (28, VVc(0.0, -1.0, 0.0)), (50, VVc(0.0, -1.0, 0.0)), (70, VVc(0.0, -1.0, 0.0)), (90, R_), (119, R_)],
                          mao=[(0, 0.0), (119, 0.0)], forma="pinca", forma_w=[(0, 0.0), (16, 0.0), (22, 1.0), (68, 1.0), (74, 0.0), (119, 0.0)])
    CH["CAB"] = [(0, 0.0), (8, -18.0), (28, -20.0), (44, -4.0), (70, -2.0), (90, 0.0), (119, 0.0)]
    CH["VIRA"] = [(0, 0.0), (8, -28.0), (28, -26.0), (44, 0.0), (119, 0.0)]
    CH["GIRO"] = [(0, 0.0), (10, -8.0), (28, -8.0), (44, 0.0), (119, 0.0)]
    CH["HF"] = [(0, 0.0), (36, 0.0), (46, 0.06), (88, 0.06), (100, 0.0), (119, 0.0)]
    CH["QP"] = [(0, 0.0), (36, 0.0), (50, -5.0), (80, -5.0), (100, 0.0), (119, 0.0)]
    CH["DZ"] = [(0, 0.0), (10, -0.008), (28, -0.008), (46, -0.005), (100, 0.0), (119, 0.0)]
    PERNA["Right"] = dict(f=[(0, 0.0), (36, 0.0), (46, 0.12), (96, 0.12), (106, 0.0), (119, 0.0)], lat=Z,
                          z=[(0, 0.0), (36, 0.0), (41, 0.03), (46, 0.0), (96, 0.0), (101, 0.03), (106, 0.0), (119, 0.0)], p=None, abre=Z)
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, 36), (46, 96), (106, N - 1)]}

elif MODO == "gari":
    # LAÇO 72 q (2,4 s): varre com a vassoura (objeto "vassoura", 1,5 m): mão E em cima (frente do peito), mão D embaixo no cabo,
    # tronco ~15° à frente; 2 varridas por laço (a palha vai da esquerda para a direita e volta, sempre no chão), o tronco gira
    # junto, o peso vai para o lado da varrida e cada pé dá um passinho curto (marca o lugar) a cada varrida.
    N = 72
    def perg(k, fase): return lambda fr: math.sin(TWO_PI * (k * fr / N + fase))
    EXTRA = dict(st=perg(2, 0.0), st2=perg(2, 0.25))
    GARI = dict(frente=0.58, lado=-0.30, varre=0.10, topo=Vector(globals().get("GA_TOPO", (0.30, -0.10, -0.16))), entre=0.30, curva=globals().get("GA_CURVA", 0.40))
    PERNA["Left"] = dict(f=Z, lat=Z, z=[(0, 0.0), (6, 0.0), (12, 0.018), (18, 0.0), (71, 0.0)], p=None, abre=Z)
    PERNA["Right"] = dict(f=Z, lat=Z, z=[(0, 0.0), (42, 0.0), (48, 0.018), (54, 0.0), (71, 0.0)], p=None, abre=Z)
    CONT = {"LeftPe": [(0, 6), (18, N - 1)], "RightPe": [(0, 42), (54, N - 1)]}

elif MODO == "andar_guarda_chuva" or MODO == "parado_guarda_chuva":
    # GUARDA-CHUVA aberto na mão D acima da cabeça: cotovelo ~90°, antebraço à frente e um pouco para cima, haste quase vertical
    # (leve para trás, a copa cobre a cabeça); andar tranquilo (marcha aprovada, acerto de pés do lote 4/6) com o braço E solto,
    # ou parado (troca de peso, olha em volta, respira). Objeto "GuardaChuva" animado quadro a quadro pela mão (como o celular).
    GUARDA = dict(mao=Vector(globals().get("GC_MAO", (0.17, 0.03, 0.07))), incl=globals().get("GC_INCL", 8.0), curva=globals().get("GC_CURVA", 0.52))
    if MODO == "andar_guarda_chuva":
        N = 72; CICLO = 36
        ANDAR = dict(passo=0.36, apoio=0.62, calc_sai=0.38, hs=10.0, po=24.0, ergue=0.040, lat=0.078, dz=-0.030, bob=0.008,
                     lado=0.012, giro_bacia=5.0, giro_tronco=-4.0, qp=-1.5, col=0.0, cab=-1.0, balanco=0.08, cot_frente=0.0,
                     queda_bacia=2.0, bracos="guarda", varre=8.0, omb=0.0, ciclo=CICLO)
        CONT = {"LeftPe": [], "RightPe": []}
    else:
        N = 150
        def perg(k, fase): return lambda fr: math.sin(TWO_PI * (k * fr / N + fase))
        EXTRA = dict(peso=perg(1, 0.0), olhar=perg(1, 0.2))
        RESP = ("laco", 0, N, 37.5, 1.0)
        CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO.startswith("andar_jeito") or MODO == "chuva":
    # LAÇOS de andar de morador (no lugar, como o "andar" do jogo). Mesma marcha aprovada do lote 4, com o jeito de cada um.
    base = dict(passo=0.36, apoio=0.62, calc_sai=0.38, hs=10.0, po=24.0, ergue=0.040, lat=0.078, dz=-0.030, bob=0.008,
                lado=0.012, giro_bacia=5.0, giro_tronco=-5.0, qp=-3.0, col=-1.0, cab=-2.0, balanco=0.08, cot_frente=0.0,
                queda_bacia=2.0, bracos="solto", varre=0.0, omb=0.0)
    if MODO == "andar_jeito_1":        # tranquilo / malandro: passo largo e lento, tronco para trás, ombros soltos, balanço largo
        N = 76; CICLO = 38; base.update(passo=0.38, qp=1.5, col=1.0, cab=1.0, giro_tronco=-8.0, giro_bacia=6.0, lado=0.016, balanco=0.10, varre=10.0)
    elif MODO == "andar_jeito_2":      # idoso: passos curtos, curvado, joelhos dobrados, braços quase parados
        N = 80; CICLO = 40; base.update(passo=0.22, apoio=0.66, calc_sai=0.42, hs=6.0, po=14.0, ergue=0.026, dz=-0.045, bob=0.004,
                                         lado=0.014, giro_bacia=3.0, giro_tronco=-2.0, qp=-11.0, col=-12.0, cab=6.0, balanco=0.035, cot_frente=0.04)
    elif MODO == "andar_jeito_3":      # mãos no bolso: braços presos ao corpo, ombros um pouco erguidos
        N = 72; CICLO = 36; base.update(passo=0.34, bracos="bolso", omb=4.0, giro_tronco=-3.0, cab=-4.0)
    elif MODO == "andar_jeito_4":      # gingado: bacia e ombros balançam bem, cabeça acompanha, braços abertos
        N = 68; CICLO = 34; base.update(passo=0.36, lado=0.026, giro_bacia=9.0, giro_tronco=-11.0, queda_bacia=4.0, balanco=0.12, qp=0.5, cab=0.0, bracos="gingado")
    elif MODO == "andar_jeito_5":      # cansado/arrastado: passo curto, pés quase não sobem, tronco caído, cabeça baixa
        N = 80; CICLO = 40; base.update(passo=0.27, apoio=0.66, hs=6.0, po=16.0, ergue=0.022, dz=-0.035, bob=0.006, qp=-7.0, col=-9.0, cab=-14.0, balanco=0.04, giro_tronco=-3.0)
    else:                              # chuva: anda encolhido protegendo a cabeça com a mão D, mão E fecha a gola
        N = 60; CICLO = 30; base.update(passo=0.40, apoio=0.60, qp=-10.0, col=-9.0, cab=-14.0, omb=8.0, bracos="chuva", dz=-0.035, varre=0.0, balanco=0.0)
    ANDAR = base; ANDAR["ciclo"] = CICLO
    CONT = {"LeftPe": [], "RightPe": []}

elif MODO == "fone":
    # LAÇO 120 q: em pé, balança a cabeça no ritmo (~2 batidas/s), troca o peso no ritmo; ajeita o fone na orelha D (q14-44) e
    # volta a mão; bate o pé? não (pés plantados).
    N = 120
    def batida(fr): return math.sin(TWO_PI * fr / 15.0)            # 8 batidas por laço (2 Hz)
    EXTRA = dict(batida=batida)
    orelha = Vector(globals().get("FO_ORELHA", (0.08, 0.10, 0.12)))      # mão por fora da orelha (indicador longe do rosto)
    BRACO["Right"] = dict(w=[(0, 0.0), (8, 0.0), (20, 1.0), (40, 1.0), (54, 0.0), (119, 0.0)],
                          alvo=[(0, R_), (8, R_), (14, VVc(0.14, 0.10, -0.12)), (20, orelha), (40, orelha), (46, VVc(0.14, 0.10, -0.12)), (54, R_), (119, R_)],
                          polo=[(0, R_), (8, R_), (16, VVc(0.10, 0.45, -0.35)), (42, VVc(0.10, 0.45, -0.35)), (54, R_), (119, R_)],
                          dedos=[(0, R_), (8, R_), (20, VVc(-0.25, -0.05, 0.95)), (40, VVc(-0.25, -0.05, 0.95)), (52, R_), (119, R_)],
                          palma=[(0, R_), (8, R_), (20, VVc(0.0, -1.0, 0.0)), (40, VVc(0.0, -1.0, 0.0)), (52, R_), (119, R_)],
                          mao=[(0, 0.0), (8, 0.0), (20, 0.25), (40, 0.25), (52, 0.0), (119, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "olhar_motor":
    # curvado sobre o capô aberto (borda a ~0,9 m de altura, 0,35 m à frente dos dedos): apoia as duas mãos na borda, olha o
    # motor, a mão D entra para mexer (q44-84) e volta; endireita no fim.
    N = 120
    CH["HF"] = [(0, 0.0), (6, 0.0), (20, 0.05), (100, 0.05), (114, 0.0), (119, 0.0)]
    CH["DZ"] = [(0, 0.0), (20, -0.03), (100, -0.03), (114, 0.0), (119, 0.0)]
    CH["QP"] = [(0, 0.0), (20, -24.0), (100, -24.0), (114, 0.0), (119, 0.0)]
    CH["COL"] = [(0, 0.0), (20, -14.0), (60, -16.0), (100, -14.0), (114, 0.0), (119, 0.0)]
    CH["CAB"] = [(0, 0.0), (20, -14.0), (60, -18.0), (100, -14.0), (114, 0.0), (119, 0.0)]
    CH["VIRA"] = [(0, 0.0), (30, 0.0), (50, -8.0), (84, -8.0), (100, 0.0), (119, 0.0)]
    CH["GIRO"] = [(0, 0.0), (44, 0.0), (60, -5.0), (84, -5.0), (100, 0.0), (119, 0.0)]
    RESP = (20, 100, 30.0, 1.0)
    borda = {"Left": VVc(0.34, 0.16, 0.90), "Right": VVc(0.34, 0.16, 0.90)}
    for l in ("Left", "Right"):
        A = dict(w=[(0, 0.0), (6, 0.0), (20, 1.0), (100, 1.0), (114, 0.0), (119, 0.0)],
                 alvo=[(0, R_), (6, R_), (20, VVc(0.30, 0.10, -0.18)), (100, VVc(0.30, 0.10, -0.18)), (114, R_), (119, R_)],
                 polo=[(0, R_), (6, R_), (18, VVc(-0.05, 0.40, -0.30)), (100, VVc(-0.05, 0.40, -0.30)), (112, R_), (119, R_)],
                 dedos=[(0, R_), (6, R_), (20, VVc(1.0, 0.1, -0.4)), (100, VVc(1.0, 0.1, -0.4)), (112, R_), (119, R_)],
                 palma=[(0, R_), (6, R_), (20, VVc(0.1, 0.0, -1.0)), (100, VVc(0.1, 0.0, -1.0)), (112, R_), (119, R_)],
                 mao=[(0, 0.0), (20, 0.25), (100, 0.25), (112, 0.0), (119, 0.0)],
                 alvo_mundo=[(0, borda[l]), (119, borda[l])], mundo_w=[(0, 0.0), (8, 0.0), (20, 1.0), (100, 1.0), (112, 0.0), (119, 0.0)])
        BRACO[l] = A
    BRACO["Right"]["alvo_mundo"] = [(0, borda["Right"]), (44, borda["Right"]), (56, VVc(0.44, 0.06, 0.80)), (66, VVc(0.46, 0.02, 0.78)), (76, VVc(0.44, 0.06, 0.80)), (86, borda["Right"]), (119, borda["Right"])]
    BRACO["Right"]["mao"] = [(0, 0.0), (20, 0.25), (52, 0.25), (58, 0.6), (80, 0.6), (86, 0.25), (100, 0.25), (112, 0.0), (119, 0.0)]
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "porta_malas":
    # porta-malas a ~0,8 m à frente: a mão D abre a tampa (puxa para cima até ~1,2 m), as duas mãos descem e pegam a caixa,
    # erguem até o peito, a mão E segura a caixa contra o corpo e a mão D fecha a tampa; endireita.
    N = 150
    CH["HF"] = [(0, 0.0), (10, 0.03), (40, 0.05), (70, 0.05), (90, 0.02), (130, 0.0), (149, 0.0)]
    CH["DZ"] = [(0, 0.0), (40, -0.02), (56, -0.05), (66, -0.05), (84, -0.01), (140, 0.0), (149, 0.0)]
    CH["QP"] = [(0, 0.0), (12, -8.0), (26, -4.0), (44, -20.0), (66, -24.0), (84, -6.0), (110, -10.0), (126, -4.0), (140, 0.0), (149, 0.0)]
    CH["COL"] = [(0, 0.0), (44, -10.0), (66, -14.0), (84, -3.0), (110, -4.0), (140, 0.0), (149, 0.0)]
    CH["CAB"] = [(0, 0.0), (10, -10.0), (26, 4.0), (40, -16.0), (66, -18.0), (84, -6.0), (110, 0.0), (130, -4.0), (149, 0.0)]
    tampa0 = VVc(0.42, 0.04, 0.80); tampa1 = VVc(0.36, 0.04, 1.20)
    caixa = {"Left": VVc(0.40, 0.11, 0.66), "Right": VVc(0.40, 0.11, 0.66)}
    peito = {"Left": VVc(0.20, 0.10, 0.92), "Right": VVc(0.20, 0.10, 0.92)}
    BRACO["Right"] = dict(w=[(0, 0.0), (4, 0.0), (12, 1.0), (136, 1.0), (146, 0.0), (149, 0.0)],
                          alvo=[(0, R_), (4, R_), (12, VVc(0.32, 0.04, -0.22)), (136, VVc(0.32, 0.04, -0.22)), (146, R_), (149, R_)],
                          polo=[(0, R_), (4, R_), (12, VVc(0.0, 0.40, -0.35)), (136, VVc(0.0, 0.40, -0.35)), (146, R_), (149, R_)],
                          dedos=[(0, R_), (4, R_), (12, VVc(1.0, -0.1, 0.0)), (136, VVc(1.0, -0.1, 0.0)), (146, R_), (149, R_)],
                          palma=[(0, R_), (4, R_), (12, VVc(0.0, -0.2, 1.0)), (36, VVc(0.0, -0.2, 1.0)), (48, VVc(0.0, -1.0, 0.0)), (88, VVc(0.0, -1.0, 0.0)), (100, VVc(0.0, -0.2, -1.0)), (136, VVc(0.0, -0.2, -1.0)), (146, R_), (149, R_)],
                          mao=[(0, 0.0), (12, 0.5), (30, 0.5), (40, 0.1), (56, 0.1), (60, 0.4), (88, 0.4), (96, 0.1), (106, 0.5), (126, 0.5), (136, 0.1), (149, 0.0)],
                          alvo_mundo=[(0, tampa0), (12, tampa0), (28, tampa1), (34, tampa1), (52, caixa["Right"]), (60, caixa["Right"]), (82, peito["Right"]), (90, peito["Right"]), (102, tampa1), (108, tampa1), (126, tampa0), (132, tampa0), (149, tampa0)],
                          mundo_w=[(0, 0.0), (4, 0.0), (12, 1.0), (132, 1.0), (144, 0.0), (149, 0.0)])
    BRACO["Left"] = dict(w=[(0, 0.0), (34, 0.0), (48, 1.0), (128, 1.0), (140, 0.0), (149, 0.0)],
                         alvo=[(0, R_), (34, R_), (48, VVc(0.30, 0.10, -0.25)), (128, VVc(0.30, 0.10, -0.25)), (140, R_), (149, R_)],
                         polo=[(0, R_), (34, R_), (46, VVc(0.0, 0.40, -0.35)), (128, VVc(0.0, 0.40, -0.35)), (140, R_), (149, R_)],
                         dedos=[(0, R_), (34, R_), (48, VVc(1.0, -0.1, 0.0)), (128, VVc(1.0, -0.1, 0.0)), (140, R_), (149, R_)],
                         palma=[(0, R_), (34, R_), (48, VVc(0.0, -1.0, 0.0)), (128, VVc(0.0, -1.0, 0.0)), (140, R_), (149, R_)],
                         mao=[(0, 0.0), (48, 0.1), (56, 0.1), (60, 0.4), (128, 0.4), (138, 0.0), (149, 0.0)],
                         alvo_mundo=[(0, caixa["Left"]), (52, caixa["Left"]), (60, caixa["Left"]), (82, peito["Left"]), (149, peito["Left"])],
                         mundo_w=[(0, 0.0), (36, 0.0), (48, 1.0), (126, 1.0), (138, 0.0), (149, 0.0)])
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO == "lanche":
    # LAÇO 150 q: lanche na mão D em pinça na altura do peito; leva à boca (q30-46), morde (q46-56: a cabeça vai ao lanche), baixa
    # e mastiga (cabeça mexe de leve); a pinça nunca entra na boca (≥1 cm).
    N = 150
    peito_ = VVc(0.20, 0.06, -0.20); boca = Vector(globals().get("LA_BOCA", (0.235, -0.07, 0.03)))
    BRACO["Right"] = dict(w=[(0, 1.0), (149, 1.0)],
                          alvo=[(0, peito_), (28, peito_), (38, VVc(0.23, 0.0, -0.08)), (46, boca), (56, boca), (66, VVc(0.23, 0.0, -0.10)), (80, peito_), (149, peito_)],
                          polo=[(0, VVc(-0.10, 0.35, -0.35)), (28, VVc(-0.10, 0.35, -0.35)), (44, VVc(0.05, 0.30, -0.45)), (58, VVc(0.05, 0.30, -0.45)), (80, VVc(-0.10, 0.35, -0.35)), (149, VVc(-0.10, 0.35, -0.35))],
                          dedos=[(0, VVc(0.8, -0.4, 0.3)), (28, VVc(0.8, -0.4, 0.3)), (46, VVc(0.3, -0.75, 0.5)), (56, VVc(0.3, -0.75, 0.5)), (80, VVc(0.8, -0.4, 0.3)), (149, VVc(0.8, -0.4, 0.3))],
                          palma=[(0, VVc(0.0, -0.4, -0.9)), (28, VVc(0.0, -0.4, -0.9)), (46, VVc(-0.6, -0.3, -0.7)), (56, VVc(-0.6, -0.3, -0.7)), (80, VVc(0.0, -0.4, -0.9)), (149, VVc(0.0, -0.4, -0.9))],
                          mao=[(0, 0.0), (149, 0.0)], forma="pinca")
    def mastiga(fr):
        if fr < 58 or fr > 120: return 0.0
        return ss_((fr - 58) / 6.0) * ss_((120 - fr) / 6.0) * math.sin(TWO_PI * (fr - 58) / 16.0)
    EXTRA = dict(mastiga=mastiga)
    CH["CAB"] = [(0, 0.0), (30, -2.0), (46, -6.0), (52, -9.0), (58, -4.0), (80, -2.0), (149, 0.0)]
    CH["VIRA"] = [(0, 0.0), (20, 8.0), (40, 2.0), (90, 0.0), (120, -8.0), (140, -3.0), (149, 0.0)]
    CH["HL"] = [(0, 0.0), (40, 0.008), (110, -0.008), (149, 0.0)]
    CH["QR"] = [(0, 0.0), (40, -1.0), (110, 1.0), (149, 0.0)]
    CONT = {"LeftPe": [(0, N - 1)], "RightPe": [(0, N - 1)]}

elif MODO in ("andar_apressado", "andar_com_medo"):
    # LAÇO no lugar (como o "andar" do jogo): o chão corre para trás sob o pé de apoio; velocidade natural no relatório.
    # Ciclo da marcha (pé E, φ): 0 = calcanhar toca (ponta 12° p/ cima, rola no calcanhar até chapar), chapado, calcanhar sobe
    # (gira na bola, dedos dobram), φ_s = ponta sai; balanço até o próximo toque. Pé D meio ciclo depois.
    # Bacia: desce no duplo apoio e sobe no apoio simples (2×/ciclo), vai p/ o lado do pé de apoio, gira p/ a perna da frente;
    # tronco gira ao contrário; braços balançam opostos às pernas.
    if MODO == "andar_apressado":
        N = 52; CICLO = 26                                  # 2 ciclos de 0,87 s (138 passos/min)
        ANDAR = dict(passo=0.46, apoio=0.59, calc_sai=0.34, hs=12.0, po=30.0, ergue=0.050, lat=0.072, dz=-0.026, bob=0.010,
                     lado=0.012, giro_bacia=6.0, giro_tronco=-7.0, qp=-6.0, col=-3.0, cab=-4.0, balanco=0.15, cot_frente=0.10,
                     queda_bacia=2.5)
    else:
        N = 72; CICLO = 36                                  # 2 ciclos de 1,2 s (100 passos/min), passos curtos
        ANDAR = dict(passo=0.30, apoio=0.64, calc_sai=0.40, hs=8.0, po=20.0, ergue=0.035, lat=0.080, dz=-0.050, bob=0.006,
                     lado=0.010, giro_bacia=4.0, giro_tronco=-4.0, qp=-9.0, col=-7.0, cab=-13.0, balanco=0.03, cot_frente=0.0,
                     queda_bacia=1.5)
    ANDAR["ciclo"] = CICLO
    CONT = {"LeftPe": [], "RightPe": []}

# ---------------------------------------------------------------- marcha (no lugar)
def fase(fr, l):
    ph = (fr / ANDAR["ciclo"]) % 1.0
    return ph if l == "Left" else (ph + 0.5) % 1.0
def pe_andar(l, fr):
    """(tornozelo-alvo, p, apoio?) do pé l no quadro fr — p > 0 calcanhar acima (gira na bola), p < 0 ponta acima (gira no calcanhar)"""
    A = ANDAR; ph = fase(fr, l); s = A["apoio"]; v = 2 * A["passo"] / A["ciclo"]           # m por quadro
    lat = fora_de(l) * A["lat"]
    X_hs = X_FIM + 0.5 * (2 * A["passo"] * s) - (X_PE - X_CALC)                     # calcanhar no toque: meio apoio sob a bacia
    def calc_x(phx): return X_hs - v * phx * A["ciclo"]
    hr = 0.07
    if ph < s:
        xh = calc_x(ph); h = O + F * xh + lat
        if ph < hr:                                                                    # rola no calcanhar
            p = -A["hs"] * (1 - ss_(ph / hr)); return tornozelo_calc(h, p), p, True
        if ph < A["calc_sai"]: return tornozelo_calc(h, 0.0), 0.0, True                   # chapado
        u = (ph - A["calc_sai"]) / (s - A["calc_sai"]); p = A["po"] * (u ** 1.3)      # calcanhar sobe, gira na bola
        b = O + F * (xh + D_HB) + lat + U * 0.014
        return tornozelo_pitch(b, p), p, True
    # balanço
    u = (ph - s) / (1 - s)
    b_to = O + F * (calc_x(s) + D_HB) + lat + U * 0.014; A0 = tornozelo_pitch(b_to, A["po"])
    A1 = tornozelo_calc(O + F * X_hs + lat, -A["hs"])
    m = 10 * u ** 3 - 15 * u ** 4 + 6 * u ** 5
    pos = A0.lerp(A1, m) + U * (A["ergue"] * math.sin(math.pi * min(1.0, u * 1.15)) ** 1.2)
    p = A["po"] * (1 - ss_(u / 0.45)) + (-A["hs"]) * ss_((u - 0.35) / 0.65)
    return pos, p, False
if ANDAR:
    for l in ("Left", "Right"):
        fs = [fr for fr in range(N) if pe_andar(l, fr)[2]]
        tr = []; a = None
        for fr in range(N):
            if fr in fs and a is None: a = fr
            if fr not in fs and a is not None: tr.append((a, fr - 1)); a = None
        if a is not None: tr.append((a, N - 1))
        CONT[l + "Pe"] = tr

# ---------------------------------------------------------------- resolve marcadores "R"
def resolve(l, chave, kn):
    return [(t, (REP[l][chave] if (isinstance(v, str) and v == R_) else v)) for t, v in kn]
for l, A in BRACO.items():
    for k in ("alvo", "polo", "dedos", "palma"): A[k] = resolve(l, k, A[k])

def resp(fr):
    if RESP is None: return 0.0
    if RESP[0] == "laco": return RESP[4] * math.sin(TWO_PI * fr / RESP[3]) if N % RESP[3] == 0 else RESP[4] * math.sin(TWO_PI * round(N / RESP[3]) * fr / N)
    a, b, per, amp = RESP
    if fr <= a or fr >= b: return 0.0
    env = ss_((fr - a) / 6.0) * ss_((b - fr) / 6.0)
    return amp * env * math.sin(TWO_PI * (fr - a) / per)

# ---------------------------------------------------------------- celular (pegada APROVADA)
if CELULAR:
    PEG = {k: Quaternion(v) for k, v in json.load(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lote4_pegada_celular.json")).items()}
    ENC = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/celular_encaixe_APROVADO.json"))
    MREL = Matrix.LocRotScale(Vector(ENC["pos"]), Quaternion(ENC["rot_wxyz"]), Vector((1, 1, 1)))
    CEL = bpy.data.objects["Celular_filmar"]; ESC_CEL = CEL.scale[0]
    pbh = G.pose.bones["RightHand"]
    _e_cel = MREL.to_3x3().inverted() @ (pbh.matrix.to_3x3().normalized().inverted() @ (G.matrix_world.inverted().to_3x3() @ (PH("RightHandMiddle1") - PH("RightHand"))))
    SX = 1.0 if _e_cel.x >= 0 else -1.0
    def cel_mundo(): return G.matrix_world @ G.pose.bones["RightHand"].matrix @ MREL @ Matrix.Scale(ESC_CEL, 4)

# ---------------------------------------------------------------- pose
SOBE = {}; INFO = {}; DZ_EXTRA = {}
def ref_frame(l, tipo):
    return Wm("Head") if tipo == "cabeca" else Wm("Spine2")
REF0 = {"peito": MS0, "cabeca": MH0}
def ponto_local(l, tipo, c):           # (frente, fora, cima) rel. ao ombro na pose de pé -> local do referencial
    return REF0[tipo].inverted() @ (SH0[l] + desc(l, c))
def dir_local(l, tipo, c):
    return REF0[tipo].to_3x3().inverted() @ desc(l, c).normalized()
DEDOS = ("Index", "Middle", "Ring", "Pinky")
def mao_curva(l, c, wb):
    """c: −1 = dedos esticados (palma aberta), 0 = como na pose de pé, 1 = punho fechado"""
    for d in DEDOS:
        for k, (aberto, fechado) in ((1, (4, 80)), (2, (4, 92)), (3, (2, 62))):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
            e = FIMB[pb.name].to_euler('XYZ')
            if c >= 0: x = e.x + (math.radians(fechado) - e.x) * c
            else: x = e.x + (math.radians(aberto) - e.x) * (-c)
            pb.rotation_euler = (e.x + (x - e.x) * wb, e.y, e.z)
    if c > 0.5:                                              # polegar deita por cima do indicador/médio (sem gancho)
        k_ = (c - 0.5) / 0.5 * wb
        for k, ang in ((1, 14), (2, 22), (3, 26)):
            pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; e = FIMB[pb.name].to_euler('XYZ')
            pb.rotation_euler = (e.x + math.radians(ang) * k_, e.y, e.z)
    upd()

def mao_pinca(l, w):
    """pinça polegar-indicador (segura cigarro/carta), demais dedos recolhidos — dobras moderadas, polegar quase reto"""
    for d, angs in (("Index", (32, 42, 22)), ("Middle", (55, 70, 40)), ("Ring", (60, 72, 40)), ("Pinky", (62, 70, 38)), ("Thumb", (12, 18, 14))):
        for k, a in zip((1, 2, 3), angs):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; e = FIMB[pb.name].to_euler('XYZ')
            pb.rotation_euler = (e.x + (math.radians(a) - e.x) * w, e.y, e.z)
    upd()
HFX = {}
def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis = FIMB[pb.name].copy()
    upd()
    c = {k: spline(v, fr) for k, v in CH.items()}
    r = resp(fr)
    if MODO == "sacudir_punho":
        pm = EXTRA["pump"](fr); c["COL"] += -2.5 * pm; c["HF"] += 0.006 * pm; c["CAB"] += -2.0 * pm; c["GIRO"] += 2.0 * pm
    if MODO == "filmar":
        pan = EXTRA["pan"](fr); pz = EXTRA["peso"](fr); pz = math.tanh(2.2 * pz) / math.tanh(2.2)
        c["GIRO"] += 9.0 * pan; c["QY"] += 3.0 * pan; c["HL"] += 0.014 * pz; c["QR"] += -1.6 * pz; c["LATS"] += 1.0 * pz; c["DZ"] += -0.004 - 0.003 * abs(pz)
        c["COL"] += -2.0; c["QP"] += -1.0
        lv = sino(fr, 100, 16, N)                            # olha por cima do celular
        c["CAB"] += -7.0 * (1 - lv) + 3.0 * lv; c["VIRA"] += 4.0 * pan * (1 - lv) + 6.0 * lv; c["INC"] += 2.0 * pan
    if MODO == "encostado":
        o_ = EXTRA["olhar"](fr); p_ = EXTRA["peso"](fr)
        c["VIRA"] += 28.0 * o_; c["CAB"] += -3.0 + 2.0 * math.sin(TWO_PI * 2 * fr / N); c["INC"] += 3.0 * o_
        c["HL"] += 0.004 * p_; c["QR"] += 0.6 * p_
    c["HF"] += HFX.get(fr, 0.0)
    if MODO == "fone":
        b_ = EXTRA["batida"](fr); c["CAB"] += 3.0 * b_; c["DZ"] += -0.002 - 0.002 * b_ * b_; c["HL"] += 0.006 * math.sin(TWO_PI * fr / 60.0); c["QR"] += 0.8 * math.sin(TWO_PI * fr / 60.0)
        c["INC"] += 2.0 * math.sin(TWO_PI * fr / 30.0)
    if MODO == "lanche": c["CAB"] += 1.5 * EXTRA["mastiga"](fr)
    if MODO == "parado_guarda_chuva":
        pz = math.tanh(2.2 * EXTRA["peso"](fr)) / math.tanh(2.2); o_ = EXTRA["olhar"](fr)
        c["HL"] += 0.014 * pz; c["QR"] += -1.6 * pz; c["LATS"] += 1.0 * pz; c["DZ"] += -0.004 - 0.003 * pz * pz
        c["VIRA"] += 22.0 * o_; c["CAB"] += 2.0 + 3.0 * math.sin(TWO_PI * 2 * fr / N); c["GIRO"] += 4.0 * o_
    if MODO == "gari":
        st = EXTRA["st"](fr); st2 = EXTRA["st2"](fr)
        c["QP"] += -8.0; c["COL"] += -7.0; c["GIRO"] += -8.0 + -8.0 * st; c["QY"] += -2.0 - 3.0 * st; c["HL"] += -0.012 * st; c["QR"] += 1.2 * st
        c["CAB"] += -14.0 + 2.0 * st2; c["VIRA"] += -6.0 * st; c["DZ"] += -0.012 - 0.003 * st2 * st2
    if ANDAR:
        A = ANDAR; ph = (fr / A["ciclo"]) % 1.0
        c["DZ"] += A["dz"] - A["bob"] * math.cos(2 * TWO_PI * ph) + DZ_EXTRA.get(fr, 0.0)
        c["HL"] += A["lado"] * math.sin(TWO_PI * (ph - 0.02))
        c["QY"] += -A["giro_bacia"] * math.cos(TWO_PI * ph)
        c["QR"] += -A["queda_bacia"] * math.sin(TWO_PI * ph)
        c["GIRO"] += -A["giro_tronco"] * math.cos(TWO_PI * ph)
        c["QP"] += A["qp"]; c["COL"] += A["col"]; c["CAB"] += A["cab"] + 1.0 * math.cos(2 * TWO_PI * ph)
        c["VIRA"] += -(A["giro_tronco"] * 0.0) * math.cos(TWO_PI * ph)
        c["HF"] += 0.02 if MODO == "andar_apressado" else 0.0
        if MODO == "andar_com_medo":
            c["VIRA"] += 22.0 * math.sin(TWO_PI * fr / N) ; c["INC"] += 3.0 * math.sin(TWO_PI * fr / N)
            c["OMB_L"] += 9.0; c["OMB_R"] += 9.0
        if A.get("varre"): c["VIRA"] += A["varre"] * math.sin(TWO_PI * fr / N)
        if A.get("omb"): c["OMB_L"] += A["omb"]; c["OMB_R"] += A["omb"]
        if A.get("bracos") == "gingado": c["INC"] += 3.0 * math.sin(TWO_PI * ph); c["LATS"] += 2.0 * math.sin(TWO_PI * ph)
    Mh = Wm("Hips")
    Mh.translation = Mh.translation + F * c["HF"] + L * c["HL"] + U * (c["DZ"] + 0.003 * r)
    setW("Hips", Mh)
    rotW("Hips", Quaternion(U, math.radians(c["QY"])))
    rotW("Hips", Quaternion(EIXO, math.radians(c["QP"])))
    rotW("Hips", Quaternion(F, math.radians(-c["QR"])))
    col = c["COL"] + 1.2 * r
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(col / 3)))
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(F, math.radians(-c["LATS"] / 3)))
    eixo_t = (P("Neck") - P("Hips")).normalized()
    giro_total = c["GIRO"] - c["QY"]                        # tronco: giro pedido em relação ao mundo, descontado o da bacia
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(eixo_t, math.radians(giro_total / 3)))
    # cabeça: compensa o giro do tronco (olhar estável) + o que foi pedido
    cab = c["CAB"] - 0.5 * (c["COL"] + c["QP"]) * (0.0 if MODO in ("abaixar",) else 0.35)
    rotW("Neck", Quaternion(EIXO, math.radians(cab * 0.45))); rotW("Head", Quaternion(EIXO, math.radians(cab * 0.55)))
    eixo_c = (P("Head") - P("Neck")).normalized(); vira = c["VIRA"] - (c["GIRO"] if ANDAR else 0.0) * 0.8
    rotW("Neck", Quaternion(eixo_c, math.radians(vira * 0.45))); rotW("Head", Quaternion(eixo_c, math.radians(vira * 0.55)))
    fh = (Wm("Head").to_3x3() @ (MH0.to_3x3().inverted() @ F)).normalized()
    rotW("Neck", Quaternion(fh, math.radians(-c["INC"] * 0.4))); rotW("Head", Quaternion(fh, math.radians(-c["INC"] * 0.6)))
    # ---- pernas
    info = {}
    for l in ("Left", "Right"):
        fora = fora_de(l)
        if ANDAR:
            a_pe, p, apoio = pe_andar(l, fr); a_pe = a_pe + U * SOBE.get((fr, l), 0.0)
            polo = P(l + "UpLeg") + F * 0.6 + fora * 0.05 + U * 0.0
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a_pe, polo)
            Rf = (Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l])
            Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
            limitar_tornozelo(l, plant_max=33.0, dorsi_max=18.0)
            if apoio and p > 0.5: dedos_pe(l, min(p, 35))
            elif not apoio:                                 # dedos voltam devagar no início do balanço (método do lote 4 aprovado)
                u_ = (fase(fr, l) - ANDAR["apoio"]) / (1 - ANDAR["apoio"]); d_ = min(ANDAR["po"], 35) * (1 - ss_(u_ / 0.35))
                if d_ > 0.5: dedos_pe(l, d_)
            info[l] = round(p); INFO[(fr, l)] = (P(l + "Foot") - P(l + "UpLeg")).length / LEGLEN
            continue
        Pp = PERNA[l]; abre = suave(Pp["abre"], fr)
        polo = P(l + "Leg") + F * (0.30 + 0.25 * abre) + fora * (0.04 + globals().get("ABRE_FORA", 0.34) * abre) + U * 0.05
        side = 1.0 if l == "Left" else -1.0
        b = V(B_X + suave(Pp["f"], fr), side * (LAT_FIM + suave(Pp["lat"], fr)) + suave(Pp.get("desl", Z), fr),
              O.z + 0.014 + suave(Pp["z"], fr)) + U * SOBE.get((fr, l), 0.0)
        p = suave(Pp["p"], fr) if Pp["p"] else 0.0
        a_pe = tornozelo_pitch(b, p)
        for _ in range(80):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a_pe, polo)
            if tz_de(l, p) <= 17.0 or p >= 50: break
            p += 0.5; a_pe = tornozelo_pitch(b, p)
        Rf = (Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l])
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        limitar_tornozelo(l)
        dedos_pe(l, min(p, 35))
        info[l] = round(p); INFO[(fr, l)] = (P(l + "Foot") - P(l + "UpLeg")).length / LEGLEN
    # ---- ombros (clavícula sobe com o braço erguido / encolhe de medo)
    for l in ("Left", "Right"):
        th_ = c["OMB_L" if l == "Left" else "OMB_R"]
        if abs(th_) < 0.05: continue
        clav = (P(l + "Arm") - P(l + "Shoulder")); up_t = (P("Neck") - P("Spine2")); upp = up_t - clav.normalized() * up_t.dot(clav.normalized())
        if upp.length > 1e-5:
            th = math.radians(th_); alvo_c = clav.normalized() * math.cos(th) + upp.normalized() * math.sin(th)
            rotW(l + "Shoulder", clav.normalized().rotation_difference(alvo_c))
    # ---- braços
    if ANDAR: bracos_andar(fr, c)
    for l, A in BRACO.items():
        wb = suave(A["w"], fr)
        if wb < 1e-4: continue
        tipo = FRAME_REF[l]; Mr = ref_frame(l, tipo)
        off = vspl(A["alvo"], fr)
        if MODO == "sacudir_punho" and l == "Right":
            pm = EXTRA["pump"](fr); off = off + VVc(0.045, 0.0, 0.025) * pm
        if l in EXTRA_ALVO: off = off + EXTRA_ALVO[l](fr)
        alvo = Mr @ ponto_local(l, tipo, off)
        if "alvo_mundo" in A:
            wm_ = suave(A["mundo_w"], fr)
            if wm_ > 0: alvo = alvo.lerp(O + desc(l, vspl(A["alvo_mundo"], fr)), wm_)
        polo = Mr @ ponto_local(l, tipo, vspl(A["polo"], fr))
        sh_ = P(l + "Arm"); dd = alvo - sh_; Rb = BRACO0[l]["la"] + BRACO0[l]["lb"]; r0 = 0.82 * Rb
        if dd.length > r0: alvo = sh_ + dd.normalized() * (r0 + 0.12 * Rb * math.tanh((dd.length - r0) / (0.12 * Rb)))
        la_, lb_ = BRACO0[l]["la"], BRACO0[l]["lb"]; rmin = math.sqrt(la_ * la_ + lb_ * lb_ - 2 * la_ * lb_ * math.cos(math.radians(180 - 132)))
        r1 = rmin + 0.035; dd = alvo - sh_
        if dd.length < r1: alvo = sh_ + dd.normalized() * (r1 - 0.035 * math.tanh((r1 - dd.length) / 0.035))
        R3 = Mr.to_3x3().normalized()
        e_ = (R3 @ dir_local(l, tipo, vspl(A["dedos"], fr))).normalized()
        pa_ = (R3 @ dir_local(l, tipo, vspl(A["palma"], fr))).normalized()
        def monta(alvo_):
            braco_ik(l, alvo_, polo); mao_orientar(l, e_, pa_); mao_curva(l, spline(A["mao"], fr), wb)
            if A.get("forma") == "pinca": mao_pinca(l, suave(A["forma_w"], fr) if "forma_w" in A else 1.0)
        monta(alvo)
        if "afastar" in A and A["afastar"][0] <= fr <= A["afastar"][1]:       # mão encostada no corpo: nunca dentro (folga 1 cm na MALHA)
            _dv = {"cima": U, "fora": (fora_de(l) * 0.8 + U * 0.2).normalized()}.get(A["afastar"][2] if len(A["afastar"]) > 2 else "", F)
            fw_ = (Wm("Spine2").to_3x3().normalized() @ (MS0.to_3x3().inverted() @ _dv)).normalized()
            for _ in range(10):
                pen = penetracao(l)
                if pen <= 0.001: break
                alvo = alvo + fw_ * (pen + 0.002); monta(alvo)
        k = 1.0 - ss_(wb / 0.15)
        if k > 0:
            for pb in G.pose.bones:
                if pb.name.startswith((l + "Arm", l + "ForeArm", l + "Hand")):
                    A_ = pb.matrix_basis; B_ = FIMB[pb.name]; la2, ra2, sa2 = A_.decompose(); lb2, rb2, sb2 = B_.decompose()
                    pb.matrix_basis = Matrix.LocRotScale(la2.lerp(lb2, k), ra2.slerp(rb2, k), sa2.lerp(sb2, k))
            upd()
    if CELULAR: braco_celular(fr, c)
    if GUARDA: braco_guarda(fr)
    if GARI: braco_gari(fr)
    return info

VASS = bpy.data.objects.get("vassoura")
VASS_L = [v.co.copy() for v in VASS.data.vertices] if VASS else []
def pega(l):
    e_ = (PH(l + "HandMiddle1") - PH(l + "Hand")).normalized(); pa_ = (rot_w(l + "Hand") @ MAO[l]["p"]).normalized()
    return PH(l + "Hand") + e_ * 0.045 + pa_ * 0.050
VASS_C = Vector((0.0, 0.0, 0.0))
if VASS:
    _hv = [v for v in VASS_L if v.z > 0.6]
    if _hv: VASS_C = Vector((sum(v.x for v in _hv) / len(_hv), sum(v.y for v in _hv) / len(_hv), 0.0))
R_CABO = 0.016
HANDV = [i for i, d_ in enumerate(DONO) if d_.startswith(("LeftHand", "RightHand"))]
def cabo_medir(P0, d2, vs_):
    """penetração máx (m), direção radial do vértice mais fundo e vão mínimo, por mão, dos vértices da mão no cabo (eixo P0+t·d2)"""
    out = {}
    for i in HANDV:
        v = vs_[i]; w = v - P0; t = w.dot(d2)
        if t < 0.25 or t > 1.50: continue
        rad = w - d2 * t; dist = rad.length; l_ = "Left" if DONO[i].startswith("Left") else "Right"
        pen = R_CABO - dist; o = out.setdefault(l_, [-1.0, None, 9.0])
        if pen > o[0]: o[0] = pen; o[1] = rad.normalized() if dist > 1e-6 else Vector((1, 0, 0))
        o[2] = min(o[2], dist - R_CABO)
    return out
def braco_gari(fr):
    st = EXTRA["st"](fr); st2 = EXTRA["st2"](fr)
    Ms = Wm("Spine2"); fw = (Ms.to_3x3() @ (MS0.to_3x3().inverted() @ F)); fw.z = 0; fw.normalize(); rt = fw.cross(U).normalized()
    B = O + F * (X_FIM + GARI["frente"] + 0.03 * st2) + rt * (GARI["lado"] + GARI["varre"] * st); B.z = O.z
    T = Ms @ (MS0.inverted() @ (SH0["Right"] + desc("Right", GARI["topo"])))
    d = (T - B).normalized(); sT = (T - B).length
    alvo = {"Right": T, "Left": B + d * (sT - GARI["entre"])}
    for l in ("Right", "Left"):
        Gp = alvo[l]; n = Gp - P(l + "Arm"); n = n - d * n.dot(d); n.normalize()
        pal = n; e = (pal.cross(d) if l == "Right" else d.cross(pal)).normalized()
        if e.dot(U) > 0.6: e = -e
        wrist = Gp - pal * 0.050 - e * 0.045
        polo = P(l + "Arm") + fora_de(l) * 0.40 - U * 0.35 - fw * 0.05
        braco_ik(l, wrist, polo); mao_orientar(l, e, pal); mao_curva(l, GARI["curva"], 1.0)
    gT, gB = pega("Right"), pega("Left")
    import numpy as _np
    vs_, _, _, _ = malha()
    for volta in range(2):                                # cabo no oco da mão: busca o deslocamento (⟂ ao cabo) com 0 penetração e menor vão
        d2 = (gT - gB).normalized()
        if d2.z < 0.05: d2 = d
        a1 = d2.cross(U); a1 = a1.normalized() if a1.length > 1e-4 else rt; a2 = d2.cross(a1).normalized()
        D2 = _np.array(d2[:]); A1 = _np.array(a1[:]); A2 = _np.array(a2[:])
        novo = {}
        for l_, g_ in (("Right", gT), ("Left", gB)):
            V_ = _np.array([vs_[i][:] for i in HANDV if DONO[i].startswith(l_)])
            W_ = V_ - _np.array(g_[:]); t_ = W_ @ D2; m_ = _np.abs(t_) < 0.07; W_ = W_[m_]; t_ = t_[m_]
            Rr = W_ - _np.outer(t_, D2); x_ = Rr @ A1; y_ = Rr @ A2
            melhor = None
            for ox in _np.linspace(-0.03, 0.03, 25):
                for oy in _np.linspace(-0.03, 0.03, 25):
                    dist = _np.hypot(x_ - ox, y_ - oy); pen = R_CABO - dist.min(); vao = dist.min() - R_CABO
                    nota = (max(pen, 0.0) * 10.0, abs(vao - 0.002) if pen <= 0 else 0.0)
                    if melhor is None or nota < melhor[0]: melhor = (nota, ox, oy)
            novo[l_] = g_ + a1 * float(melhor[1]) + a2 * float(melhor[2])
        gT, gB = novo["Right"], novo["Left"]
    d2 = (gT - gB).normalized()
    if d2.z < 0.05: d2 = d
    Zv = d2; Xv = Zv.cross(U); Xv = Xv.normalized() if Xv.length > 1e-4 else rt; Yv = Zv.cross(Xv).normalized()
    M = Matrix((Xv, Yv, Zv)).transposed().to_4x4(); M.translation = gB - d2 * ((gB.z - O.z) / d2.z)
    M.translation = M.translation - (M.to_3x3() @ VASS_C)
    mz = min((M @ v).z for v in VASS_L)
    M.translation = M.translation - d2 * ((mz - O.z) / d2.z)
    INFO[(fr, "vass")] = M.copy()
    INFO[(fr, "vass_eixo")] = 0.0

GC = bpy.data.objects.get("GuardaChuva")
if GC:
    GC_L = [v.co.copy() for v in GC.data.vertices]
    GC_ESC = GC.scale[0]
    import numpy as _np
    _GL = _np.array([v[:] for v in GC_L])
    GC_COPA = _np.nonzero(_GL[:, 2] > 0.30)[0]                  # pano, varetas, corredor (longe da pegada)
CABEC = [i for i, d_ in enumerate(DONO) if d_.startswith(("Head", "Neck"))]
HANDR = [i for i, d_ in enumerate(DONO) if d_.startswith("RightHand")]
def braco_guarda(fr):
    G_ = GUARDA; Ms = Wm("Spine2"); fw = (Ms.to_3x3() @ (MS0.to_3x3().inverted() @ F)); fw.z = 0; fw.normalize(); rt = fw.cross(U).normalized()
    bob = math.sin(TWO_PI * fr / 36.0) if ANDAR else 0.0
    alvo = Ms @ ponto_local("Right", "peito", G_["mao"] + VVc(0.0, 0.0, 0.004 * bob))
    polo = P("RightArm") - fw * 0.10 + (-rt) * -0.30 - U * 0.40
    a = math.radians(G_["incl"])
    e = (fw * math.cos(a) + U * math.sin(a)).normalized(); pal = (-rt)
    braco_ik("Right", alvo, polo)
    m_ = MAO["Right"]; pa_ = (pal - e * pal.dot(e)).normalized(); lg_ = pa_.cross(e).normalized() * m_["sinal"]
    Rdes = Matrix((e, lg_, pa_)).transposed() @ Matrix((m_["e"], m_["l"], m_["p"])).transposed().inverted()   # mão EXATA (cabo no prumo)
    def _aplica(Rd):
        for b_ in ("Hand",) + TWB:
            if "Right" + b_ in PB: PB["Right" + b_].matrix_basis.identity()
        upd()
        fa_ = (PH("RightHand") - PH("RightForeArm")).normalized(); Rh0 = rot_w("RightHand")
        Rrel = (Rh0.inverted() @ Rd).to_quaternion(); ax_l = Rh0.inverted() @ fa_
        tw = 2 * math.atan2(Vector((Rrel.x, Rrel.y, Rrel.z)).dot(ax_l), Rrel.w)
        if tw > math.pi: tw -= 2 * math.pi
        if tw < -math.pi: tw += 2 * math.pi
        for b_, f_ in zip(TWB, TWF):
            if "Right" + b_ in PB: girar_w("Right" + b_, Quaternion(fa_, tw * f_))
        set_rot_w("RightHand", Rd); mao_curva("Right", G_["curva"], 1.0)
    _aplica(Rdes)
    A_ = e.cross(pal).normalized()                        # eixo da haste pedido (prumo, 8° para trás)
    if A_.z < 0: A_ = -A_
    for _ in range(2):                                    # linha dos nós (mindinho→indicador) no prumo junto com a haste: o cabo cabe no oco
        k_ = (PH("RightHandIndex1") - PH("RightHandPinky1")).normalized()
        if k_.dot(A_) < 0: k_ = -k_
        Rdes = k_.rotation_difference(A_).to_matrix() @ Rdes; _aplica(Rdes)
    if not GC_FINAL: return
    # eixo e centro da pegada pela mão real
    ea = (PH("RightHandMiddle1") - PH("RightHand")).normalized(); pa = (rot_w("RightHand") @ MAO["Right"]["p"]).normalized()
    ax = (e.cross(pal)).normalized()
    if ax.z < 0: ax = -ax
    g = (PH("RightHandMiddle1") + PH("RightHandMiddle3") + PH("RightHandIndex1") + PH("RightHandRing3")) * 0.25 + pa * 0.004   # oco do punho fechado
    vs_, _, fv_, _ = malha()
    a1 = ax.cross(U); a1 = a1.normalized() if a1.length > 1e-4 else rt; a2 = ax.cross(a1).normalized()
    V_ = _np.array([vs_[i][:] for i in HANDR]); W_ = V_ - _np.array(g[:]); t_ = W_ @ _np.array(ax[:])
    m_ = (t_ > -0.065 * GC_ESC) & (t_ < 0.068 * GC_ESC); W_ = W_[m_]; t_ = t_[m_]
    Rr = W_ - _np.outer(t_, _np.array(ax[:])); x_ = Rr @ _np.array(a1[:]); y_ = Rr @ _np.array(a2[:]); RH = 0.012 * GC_ESC
    melhor = None
    for ox in _np.linspace(-0.012, 0.012, 25):
        for oy in _np.linspace(-0.012, 0.012, 25):
            dist = _np.hypot(x_ - ox, y_ - oy); pen = RH - dist.min(); vao = dist.min() - RH
            nota = (max(pen, 0.0) * 10.0, math.hypot(ox, oy) + (abs(vao - 0.001) if pen <= 0 else 0.0))   # o cabo fica NO OCO da mão
            if melhor is None or nota < melhor[0]: melhor = (nota, ox, oy, pen, vao)
    g = g + a1 * float(melhor[1]) + a2 * float(melhor[2])
    X = fw - ax * fw.dot(ax); X.normalize(); Y = ax.cross(X).normalized()
    M = Matrix((X, Y, ax)).transposed().to_4x4(); M.translation = g
    M = M @ Matrix.Scale(GC_ESC, 4)
    INFO[(fr, "gc")] = M.copy(); INFO[(fr, "gc_pen")] = float(melhor[3]); INFO[(fr, "gc_vao")] = float(melhor[4])
    # folga da copa (pano/varetas) até a cabeça (malha do corpo + rosto)
    from mathutils.kdtree import KDTree
    Gw = _np.array([(M @ GC_L[i])[:] for i in GC_COPA]); kd = KDTree(len(Gw))
    for k_, pnt in enumerate(Gw): kd.insert(pnt, k_)
    kd.balance(); fol = 9.0
    for i in CABEC[::2]: fol = min(fol, kd.find(vs_[i])[2])
    for v in fv_[::3]: fol = min(fol, kd.find(v)[2])
    INFO[(fr, "gc_cabeca")] = fol

def bracos_andar(fr, c):
    A = ANDAR; ph = (fr / A["ciclo"]) % 1.0
    for l in ("Left", "Right"):
        fora = fora_de(l); sg = 1.0 if l == "Right" else -1.0          # braço D à frente quando a perna E está à frente (φ=0)
        sw = sg * math.cos(TWO_PI * (ph - 0.04))
        tb = A.get("bracos", "medo" if MODO == "andar_com_medo" else "solto")
        if tb == "guarda" and l == "Right":
            continue
        if tb == "bolso":                                                   # mãos nos bolsos da frente (punho no bolso)
            off = VVc(0.11, 0.065, -0.42) + VVc(0.004 * sw, 0.0, 0.0)       # braço afastado do tronco (≥5 mm)
            pol = VVc(-0.30, 0.35, -0.20); ded = VVc(0.15, -0.25, -1.0); pal = VVc(-1.0, -0.2, 0.0); curva = 0.35
        elif tb == "chuva":                                                 # as duas mãos seguram a gola puxada para cima da cabeça
            off = Vector(globals().get("CH_GOLA", (0.14, 0.075, 0.085))) + VVc(0.0, 0.0, 0.004 * sw)
            pol = VVc(0.35, 0.14, -0.32); ded = VVc(-0.25, -0.15, 0.95); pal = VVc(0.0, -1.0, -0.15); curva = 0.6
        elif tb == "medo":
            base = VVc(0.20, -0.07, -0.20) if l == "Right" else VVc(0.19, -0.05, -0.23)     # mãos juntas à frente do peito
            off = base + VVc(0.012 * sw, 0.0, 0.006 * abs(sw))
            pol = VVc(-0.10, 0.40, -0.30); ded = VVc(0.20, -0.85, 0.45); pal = VVc(-0.6, -0.2, -0.75); curva = 0.45
        else:
            fr_ = max(0.0, sw); tr_ = max(0.0, -sw)
            off = REP[l]["alvo"] + VVc(A["balanco"] * sw + A["cot_frente"] * 0.6, 0.01 + 0.02 * tr_ + (0.04 if tb == "gingado" else 0.0), 0.10 * fr_ * (A["balanco"] / 0.15) + 0.045 + 0.02 * tr_)
            pol = VVc(-0.35, 0.18, -0.30); ded = REP[l]["dedos"] + VVc(0.35 * fr_ + 0.2, 0.0, 0.0); pal = REP[l]["palma"]; curva = 0.30
        tipo = "peito"; Mr = Wm("Spine2")
        alvo = Mr @ ponto_local(l, tipo, off); polo = Mr @ ponto_local(l, tipo, pol)
        braco_ik(l, alvo, polo)
        R3 = Mr.to_3x3().normalized()
        mao_orientar(l, (R3 @ dir_local(l, tipo, ded)).normalized(), (R3 @ dir_local(l, tipo, pal)).normalized())
        mao_curva(l, curva, 1.0)
        if tb == "chuva":                                                   # nunca no rosto/cabeça: folga de 1 cm na MALHA
            fz = (fora_de(l) * 0.8 + U * 0.2).normalized()
            for _ in range(8):
                pen = penetracao(l)
                if pen <= 0.0005: break
                alvo = alvo + fz * (pen + 0.002); braco_ik(l, alvo, polo)
                mao_orientar(l, (R3 @ dir_local(l, tipo, ded)).normalized(), (R3 @ dir_local(l, tipo, pal)).normalized()); mao_curva(l, curva, 1.0)

def braco_celular(fr, c):
    """mão D leva o celular (pegada APROVADA) para a frente do queixo, tela para os olhos, em pé (retrato)."""
    Mh_ = Wm("Head"); olhos = Mh_ @ OLHOS_L
    Ms = Wm("Spine2"); fw = (Ms.to_3x3() @ (MS0.to_3x3().inverted() @ F)); fw.z = 0; fw.normalize()
    rt = fw.cross(U).normalized()                                      # direita do corpo
    tela = olhos + fw * CELULAR["frente"] - U * CELULAR["baixo"] + rt * CELULAR["lado"]
    tela = tela + U * (0.004 * math.sin(TWO_PI * fr / 50.0 + 0.7)) + rt * (0.003 * math.sin(TWO_PI * 2 * fr / N))
    z_t = (olhos - tela); z_t.z = 0.0; z_t.normalize()             # tela na horizontal p/ os olhos: comprido do celular no PRUMO
    x_t = (-rt) - z_t * (-rt).dot(z_t); x_t.z = 0.0; x_t.normalize()
    Xd = x_t * SX; Yd = z_t.cross(Xd); Rc = Matrix((Xd, Yd, z_t)).transposed()
    Rm = Rc @ MREL.to_3x3().inverted()                                      # mão (mundo; armadura sem giro)
    pos_mao = tela - Rm @ MREL.translation
    for it in range(5):
        e_d = (Rm @ MAO["Right"]["e"]).normalized()                    # antebraço no prolongamento da mão: punho sem dobrar/torcer
        Ec = pos_mao - e_d * BRACO0["Right"]["lb"]; mid = (P("RightArm") + pos_mao) * 0.5
        polo = Ec + (Ec - mid).normalized() * 0.3 if globals().get("CEL_POLO_MAO", True) else P("RightArm") + rt * 0.30 - U * 0.40 - fw * 0.05
        braco_ik("Right", pos_mao, polo)
        if globals().get("CEL_EXATO", True):                            # mão EXATAMENTE na rotação do celular reto (o conferidor mede o punho)
            for b_ in ("Hand",) + TWB:
                if "Right" + b_ in PB: PB["Right" + b_].matrix_basis.identity()
            upd()
            fa_ = (PH("RightHand") - PH("RightForeArm")).normalized(); Rh0 = rot_w("RightHand")
            Rdes = Rm @ G.matrix_world.to_3x3().normalized().inverted() if False else Rm
            Rbone = (Rdes @ (MAO["Right"]["_R0"] if "_R0" in MAO["Right"] else Matrix.Identity(3)))
            qd = (Rdes @ Rh0.inverted()).to_quaternion() if False else None
            # giro em volta do antebraço que leva a mão atual à desejada, repartido nos Twist (1/4, 1/2, 3/4)
            Rrel = (Rh0.inverted() @ Rdes).to_quaternion()
            ax_l = Rh0.inverted() @ fa_
            v_ = Vector((Rrel.x, Rrel.y, Rrel.z)); tw = 2 * math.atan2(v_.dot(ax_l), Rrel.w)
            if tw > math.pi: tw -= 2 * math.pi
            if tw < -math.pi: tw += 2 * math.pi
            for b_, f_ in zip(TWB, TWF):
                if "Right" + b_ in PB: girar_w("Right" + b_, Quaternion(fa_, tw * f_))
            set_rot_w("RightHand", Rdes)
        else:
            mao_orientar("Right", (Rm @ MAO["Right"]["e"]).normalized(), (Rm @ MAO["Right"]["p"]).normalized())
        for n, q in PEG.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q
        upd()
        atual = cel_mundo().translation
        erro = tela - atual
        if erro.length < 0.003: break
        pos_mao = pos_mao + erro                                       # corrige pelo celular de verdade (escala do osso)
    INFO[(fr, "cel")] = (cel_mundo().translation - (olhos + fw * CELULAR["frente"] - U * CELULAR["baixo"] + rt * CELULAR["lado"])).length
    Rc_ = cel_mundo().to_3x3().normalized()
    INFO[(fr, "prumo")] = math.degrees(Rc_.col[1].angle(U if Rc_.col[1].dot(U) > 0 else -U))       # comprido × vertical
    zf = Rc_.col[2].copy(); INFO[(fr, "tela")] = math.degrees(math.asin(max(-1, min(1, zf.z))))    # tela inclinada p/ cima/baixo

if globals().get("PROVA"):
    for fr in globals().get("PROVA_QS", (0,)):
        pose(fr)
        Ms = Wm("Spine2")
        for l in ("Left", "Right"):
            def cc(pw): return comp(l, (MS0 @ (Ms.inverted() @ pw)) - SH0[l])
            def cd(v): return comp(l, (MS0.to_3x3() @ (Ms.to_3x3().inverted() @ v)).normalized())
            print(fr, l, "punho", tuple(round(x, 3) for x in cc(P(l + "Hand"))), "cotovelo", tuple(round(x, 3) for x in cc(P(l + "ForeArm"))),
                  "dedos", tuple(round(x, 2) for x in cd(PH(l + "HandMiddle1") - PH(l + "Hand"))), "palma", tuple(round(x, 2) for x in cd(rot_w(l + "Hand") @ MAO[l]["p"])),
                  "cabeça", tuple(round(x, 3) for x in cc(P("Head"))))
    raise SystemExit
# ---------------------------------------------------------------- marcha: bacia desce o necessário para o pé alcançar
if ANDAR:
    for volta in range(1):
        falta = {}
        for fr in range(N):
            pose(fr)
            for l in ("Left", "Right"):
                if pe_andar(l, fr)[2]:
                    d = (P(l + "Foot") - P(l + "UpLeg")); alvo_pe = pe_andar(l, fr)[0] + U * SOBE.get((fr, l), 0.0)
                    dv = alvo_pe - P(l + "UpLeg"); h = math.sqrt(dv.x ** 2 + dv.y ** 2); v = -dv.z; lim = 0.975 * LEGLEN
                    if h < lim and math.sqrt(h * h + v * v) > lim: falta[fr] = max(falta.get(fr, 0.0), v - math.sqrt(lim * lim - h * h))
        if not falta: break
        for fr in range(N):
            DZ_EXTRA[fr] = DZ_EXTRA.get(fr, 0.0) - falta.get(fr, 0.0)
        # suaviza (periódico)
        v_ = [DZ_EXTRA.get(f, 0.0) for f in range(N)]
        for _ in range(3): v_ = [min(v_[f], 0.25 * v_[(f - 1) % N] + 0.5 * v_[f] + 0.25 * v_[(f + 1) % N]) for f in range(N)]
        for f in range(N): DZ_EXTRA[f] = v_[f]
    print("bacia desceu p/ alcançar (mm):", round(-min(DZ_EXTRA.values() or [0.0]) * 1000, 1))
# ---------------------------------------------------------------- parede: costas encostam na MALHA (encostado)
if PAREDE_X is not None:
    _tr = [i for i, d in enumerate(DONO) if not d.startswith(("LeftArm", "RightArm", "LeftForeArm", "RightForeArm", "LeftHand", "RightHand", "LeftShoulder", "RightShoulder"))]
    for volta in range(4):
        for fr in range(N):
            pose(fr); vs, _, fv, _ = malha()
            mf = min((vs[i] - O).dot(F) for i in _tr)
            HFX[fr] = HFX.get(fr, 0.0) - (mf - PAREDE_X)
    PAREDE_ERR = {}
    for fr in range(N):
        pose(fr); vs, _, fv, _ = malha(); PAREDE_ERR[fr] = min((vs[i] - O).dot(F) for i in _tr) - PAREDE_X
    print("costas×parede (mm): mín", round(min(PAREDE_ERR.values()) * 1000, 1), "máx", round(max(PAREDE_ERR.values()) * 1000, 1))
# ---------------------------------------------------------------- contato dos pés na MALHA (sobe/desce o alvo até encostar)
def no_chao(l, fr): return any(a <= fr <= b for a, b in CONT[l + "Pe"])
for volta in range(3 if ANDAR else 2):
    for fr in range(N):
        pose(fr); vs, _, fv, _ = malha()
        for l in ("Left", "Right"):
            dm = CHAO - min_z(vs, fv, partes=PES_M[l])
            if dm > 0 or no_chao(l, fr): SOBE[(fr, l)] = SOBE.get((fr, l), 0.0) + dm
    for l in ("Left", "Right"):
        sv = [SOBE.get((f, l), 0.0) for f in range(N)]
        if ANDAR: sv = [(sv[(i - 1) % N] + sv[i] + sv[(i + 1) % N]) / 3 if not no_chao(l, i) else sv[i] for i in range(N)]
        else: sv = [(sv[max(0, i - 1)] + sv[i] + sv[min(N - 1, i + 1)]) / 3 if not no_chao(l, i) else sv[i] for i in range(N)]
        for f in range(N): SOBE[(f, l)] = sv[f]

if ANDAR:                                                    # passada final: só corrige (sem suavizar), até convergir
    for volta in range(5):
        pior = 0.0
        for fr in range(N):
            pose(fr); vs, _, fv, _ = malha()
            for l in ("Left", "Right"):
                dm = CHAO - min_z(vs, fv, partes=PES_M[l])
                if dm > 0.0003 or (no_chao(l, fr) and abs(dm) > 0.0003): SOBE[(fr, l)] = SOBE.get((fr, l), 0.0) + dm; pior = max(pior, abs(dm))
        print("ajuste final pés (mm):", round(pior * 1000, 2))
        if pior < 0.0005: break
# ---------------------------------------------------------------- grava
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = None
GC_FINAL = True
QUADROS = []; LOG = []
for fr in range(N):
    info = pose(fr)
    QUADROS.append({pb.name: (pb.location.copy(), pb.rotation_mode, pb.rotation_quaternion.copy(), pb.rotation_euler.copy()) for pb in G.pose.bones})
    if CELULAR: QUADROS[-1]["_cel"] = cel_mundo()
    if GUARDA: QUADROS[-1]["_gc"] = INFO[(fr, "gc")]
    if GARI:
        QUADROS[-1]["_vass"] = INFO[(fr, "vass")]
        vs_, _, _, _ = malha(); Mv = INFO[(fr, "vass")]
        P0 = Mv @ VASS_C; d2 = Mv.to_3x3().normalized().col[2]
        m_ = cabo_medir(P0, d2, vs_)
        INFO[(fr, "vass_pen")] = max((v[0] for v in m_.values()), default=0.0)
        INFO[(fr, "vass_vao")] = max((v[2] for v in m_.values()), default=9.0)
        # cabo × tronco/braços (folga): menor distância do eixo a vértices do corpo fora das mãos, entre 0,3 e 1,5 m do pé do cabo
        fol = 9.0
        for i in range(0, len(vs_), 3):
            if DONO[i].startswith(("LeftHand", "RightHand")): continue
            w = vs_[i] - P0; t = w.dot(d2)
            if 0.30 < t < 1.45: fol = min(fol, (w - d2 * t).length - R_CABO)
        INFO[(fr, "vass_corpo")] = fol
    if fr % 6 == 0:
        vs, _, fv, _ = malha()
        LOG.append(f"{fr:3d} pelve {round(P('Hips').z - O.z, 3)} p E {info['Left']}° D {info['Right']}°  pé E {round((min_z(vs, fv, partes=PES_M['Left']) - CHAO) * 1000, 1)} mm"
                   f"  pé D {round((min_z(vs, fv, partes=PES_M['Right']) - CHAO) * 1000, 1)} mm  perna {round(max(INFO.get((fr, 'Left'), 0), INFO.get((fr, 'Right'), 0)), 3)}")
G.animation_data.action = acao
for fr, q in enumerate(QUADROS):
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        loc, modo, qq, ee = q[pb.name]
        pb.rotation_mode = modo; pb.location = loc
        if modo == 'QUATERNION': pb.rotation_quaternion = qq
        else: pb.rotation_euler = ee
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if modo == 'QUATERNION' else "rotation_euler", frame=fr)
if CELULAR:
    oa = bpy.data.actions.get(NOME + "_celular")
    if oa: bpy.data.actions.remove(oa)
    CEL.animation_data_create(); CEL.animation_data.action = bpy.data.actions.new(NOME + "_celular"); CEL.animation_data.action.use_fake_user = True
    CEL.rotation_mode = 'QUATERNION'
    for fr, q in enumerate(QUADROS):
        CEL.matrix_world = q["_cel"]; CEL.keyframe_insert("location", frame=fr); CEL.keyframe_insert("rotation_quaternion", frame=fr)
    CEL.hide_viewport = False
    for ch in CEL.children_recursive: ch.hide_viewport = False
    print("celular: erro máx da pegada ao alvo (mm)", round(max(v for k, v in INFO.items() if k[1] == "cel") * 1000, 1),
          "| fora do prumo máx (°)", round(max(v for k, v in INFO.items() if k[1] == "prumo"), 1), "| tela p/ cima-baixo (°)", round(min(v for k, v in INFO.items() if k[1] == "tela"), 1), round(max(v for k, v in INFO.items() if k[1] == "tela"), 1))
if GUARDA:
    oa = bpy.data.actions.get(NOME + "_guarda")
    if oa: bpy.data.actions.remove(oa)
    GC.parent = None; GC.animation_data_create(); GC.animation_data.action = bpy.data.actions.new(NOME + "_guarda"); GC.animation_data.action.use_fake_user = True
    GC.rotation_mode = 'QUATERNION'
    for fr, q in enumerate(QUADROS):
        GC.matrix_world = q["_gc"]; GC.keyframe_insert("location", frame=fr); GC.keyframe_insert("rotation_quaternion", frame=fr); GC.keyframe_insert("scale", frame=fr)
    if ANDAR:
        GC.matrix_world = QUADROS[0]["_gc"]; GC.keyframe_insert("location", frame=N); GC.keyframe_insert("rotation_quaternion", frame=N); GC.keyframe_insert("scale", frame=N)
    GC.hide_viewport = False
    print("guarda-chuva: mão×cabo entra máx (mm)", round(max(v for k, v in INFO.items() if k[1] == "gc_pen") * 1000, 1),
          "| vão dedos→cabo máx (mm)", round(max(v for k, v in INFO.items() if k[1] == "gc_vao") * 1000, 1),
          "| copa×cabeça folga mín (mm)", round(min(v for k, v in INFO.items() if k[1] == "gc_cabeca") * 1000, 1))
if GARI:
    oa = bpy.data.actions.get(NOME + "_vassoura")
    if oa: bpy.data.actions.remove(oa)
    VASS.animation_data_create(); VASS.animation_data.action = bpy.data.actions.new(NOME + "_vassoura"); VASS.animation_data.action.use_fake_user = True
    VASS.rotation_mode = 'QUATERNION'
    for fr, q in enumerate(QUADROS):
        VASS.matrix_world = q["_vass"]; VASS.keyframe_insert("location", frame=fr); VASS.keyframe_insert("rotation_quaternion", frame=fr)
    VASS.hide_set(False); VASS.hide_viewport = False
    print("vassoura: mãos×cabo entra máx (mm)", round(max(v for k, v in INFO.items() if k[1] == "vass_pen") * 1000, 1),
          "| maior vão dedos→cabo (mm)", round(max(v for k, v in INFO.items() if k[1] == "vass_vao") * 1000, 1),
          "| cabo×corpo folga mín (mm)", round(min(v for k, v in INFO.items() if k[1] == "vass_corpo") * 1000, 1))
if ANDAR:                                                    # laço: último quadro = primeiro (quadro N = quadro 0)
    q = QUADROS[0]
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        loc, modo, qq, ee = q[pb.name]
        pb.rotation_mode = modo; pb.location = loc
        if modo == 'QUATERNION': pb.rotation_quaternion = qq
        else: pb.rotation_euler = ee
        pb.keyframe_insert("location", frame=N)
        pb.keyframe_insert("rotation_quaternion" if modo == 'QUATERNION' else "rotation_euler", frame=N)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros | contatos", CONT)
if ANDAR: print("velocidade natural (no lugar):", round(2 * ANDAR["passo"] / (ANDAR["ciclo"] / 30.0), 2), "m/s | passo", ANDAR["passo"], "m | cadência", round(60 * 2 / (ANDAR["ciclo"] / 30.0)), "passos/min")
print("perna esticada (máx. quadril→tornozelo / perna):", round(max(v for k, v in INFO.items() if k[1] in ("Left", "Right")), 3))
print("\n".join(LOG))
