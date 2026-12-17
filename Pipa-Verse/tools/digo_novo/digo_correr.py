# CORRER DO DIGO feito do zero (09/10), base digo_lib (andar aprovado). Ciclo 20 quadros (0,67 s, 3 passos/s), no lugar.
# Apoio 38 % do ciclo (fase no ar entre os passos), pé de trás chuta para cima, joelho da frente sobe, corpo à frente.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix

NQ = 20; NT = 120; APOIO = 0.38; PASSO = 0.48; LARG = 0.095; ABRE = 22.0; BAL = 34.0
preparar()


def pe_correr(L, fase):
    sx = 1 if L == "Left" else -1; yz = YZ(L)
    a0 = cab_rest(f"{L}Foot"); a0 = Vector((LARG * sx, a0.y, a0.z)); v = yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"))
    if fase < APOIO:
        s = fase / APOIO; dy = -PASSO / 2 + PASSO * s
        pitch = 0.0 if s < 0.55 else 30.0 * ((s - 0.55) / 0.45) ** 1.3
        return (a0 + v + Vector((0, dy, 0))), pitch, True
    s = (fase - APOIO) / (1 - APOIO); e = 0.5 - 0.5 * math.cos(math.pi * s ** 0.8)
    rot30 = yz @ Matrix.Rotation(math.radians(30.0), 3, 'X') @ yz.inverted()
    saida = a0 + v + Vector((0, PASSO / 2, 0)) - rot30 @ v                # tornozelo no instante em que o pé sai do chão
    chegada = a0 + Vector((0, -PASSO / 2, 0))
    dz = 0.17 * math.sin(math.pi * s) ** 0.8
    return saida.lerp(chegada, e) + Vector((0, 0, dz)), None, False


P0 = {}
def calibrar_saida():
    """ângulo do tornozelo (rel. à canela) no último instante do apoio: o pé no ar começa dele, sem salto"""
    for L, sx in LADOS:
        zera(); girar("Hips", QX(6), Vector((0, 0, -0.065 - 0.022 * math.cos(2 * math.pi * 2 * (APOIO - APOIO / 2)))))
        alvo, pitch, _ = pe_correr(L, APOIO - 1e-4); perna(L, alvo, pitch, YZ(L), pela_bola=True, chao_bola=0.045)
        P0[L] = tornozelo_graus(L)
    print("tornozelo na saída do pé:", {k: round(v, 1) for k, v in P0.items()})


# olhares ao longo de 6 passadas (quadro, giro da cabeça ° (+ = esquerda dele), inclinação °(+ = baixo), giro do peito °)
OLHAR = [(0, 0, 0, 0), (18, 0, 0, 0), (28, 38, -3, 6), (40, 38, -3, 6), (50, 0, 0, 0), (60, 0, 0, 0),
         (70, -75, -6, -22), (80, -75, -6, -22), (90, 0, 0, 0), (98, 0, 0, 0), (104, -28, 14, -4), (112, -28, 14, -4), (120, 0, 0, 0)]


def olhar(q):
    q = q % NT
    for (a, *va), (b, *vb) in zip(OLHAR, OLHAR[1:]):
        if a <= q <= b:
            t_ = (q - a) / (b - a); t_ = t_ * t_ * (3 - 2 * t_)
            return [x + (y - x) * t_ for x, y in zip(va, vb)]
    return [0, 0, 0]


def pose(q):
    zera(); f = (q % NQ) / NQ; w = 2 * math.pi * f
    giro, baixo, peito = olhar(q)
    meio_e = APOIO / 2
    dz = -0.065 - 0.022 * math.cos(2 * math.pi * 2 * (f - meio_e))     # mais baixo no meio do apoio, alto no ar
    apoio = math.sin(w - 2 * math.pi * (meio_e - 0.25))                       # +1 apoio esquerdo
    yaw_q = -6.0 * math.cos(w); roll_q = -3.0 * apoio
    girar("Hips", QZ(yaw_q) @ QY(roll_q) @ QX(6), Vector((0.012 * apoio, 0, dz)))
    for n, ky, lean, kp in (("Spine", 0.4, 7, 0.2), ("Spine1", -0.4, 8, 0.35), ("Spine2", -1.0, 8, 0.45)):
        girar(n, QZ(yaw_q * ky + peito * kp) @ QY(roll_q * 0.3) @ QX(lean))
    impacto = math.sin(2 * w - 1.0)                                       # cabeça sente cada pisada
    girar("Neck", QZ(-1.5 * math.cos(w - 0.5) + 0.4 * giro) @ QX(2 + 0.4 * baixo) @ QY(-0.08 * giro))
    girar("Head", QZ(1.0 * math.cos(w - 0.8) + 0.6 * giro) @ QX(0.5 + 3.0 * impacto + 0.6 * baixo) @ QY(-0.12 * giro + 2.0 * math.sin(w)))
    for L, sx in LADOS:
        fase = f if L == "Left" else (f + 0.5) % 1
        alvo, pitch, no_chao = pe_correr(L, fase)
        if no_chao: perna(L, alvo, pitch, YZ(L), pela_bola=True, chao_bola=0.045)
        else:
            s_ = ((fase - APOIO) / (1 - APOIO))
            perna_livre(L, alvo, P0[L] * (1 - s_) ** 2 - 12.0 * math.sin(math.pi * s_), YZ(L), dedos_deitados=max(0.0, 1 - s_ / 0.35))
    for L, sx in LADOS:
        fase = f if L == "Left" else (f + 0.5) % 1
        bal = BAL * math.cos(2 * math.pi * (fase - 0.06))                   # + = para trás
        bal_a = BAL * math.cos(2 * math.pi * (fase - 0.12))
        cot = 80 + 15 * max(0.0, -bal_a / BAL) - 10 * max(0.0, bal_a / BAL)
        braco(L, ABRE, bal + 6, cot, ombro_frente=0.35 * bal, ombro_sobe=2.0 + 3.0 * max(0.0, -bal / BAL),
              mao_solta=6 * math.sin(2 * math.pi * (fase - 0.3)), palma=Vector((-sx, 0.0, 0.25)).normalized())
    bpy.context.view_layer.update()


calibrar_saida()
n, pior, qp = invasao(pose, range(0, NT, 2))
print(f"antebraço/mão a menos de 1,5 cm do corpo: {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
gravar("digo_correr", pose, NT)
lo, hi = lei_pe(NT); print(f"tornozelo: {lo:.0f}° (para cima) a {hi:.0f}° (para baixo)  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NT):.1f} cm (repouso 4,5)")
