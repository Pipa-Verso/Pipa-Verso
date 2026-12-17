ACAO="digo_puxar_linha"
# PIPA_PARADO / PUXAR_LINHA DO DIGO (11/10) = empinar_parado_APROVADA do JOGADOR (pipa_anim/empinar_parado_APROVADA_fonte.py)
# passado para o esqueleto do Digo novo, com as mesmas regras (Eduardo: "use as animações do avatar do jogador como referência"):
# mão ESQUERDA no eixo do carretel (carretel na frente da barriga, mesmo lugar do recolher/empinar do jogador), mão DIREITA na
# linha com o braço quase esticado para a pipa (32° acima da horizontal, 15° para a direita), toques na linha (puxa 6 cm para
# trás/baixo rápido e devolve devagar), balanço lateral leve, tronco reage pouco, cabeça olhando a pipa, corpo parado nos pés.
#   ACAO="digo_pipa_parado": laço de 2 s com dois toques (igual ao do jogador).
#   ACAO="digo_puxar_linha": laço de 0,8 s com um toque (puxadas seguidas, quando ele puxa a linha).
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix, Quaternion

ACAO = globals().get("ACAO", "digo_pipa_parado")
if ACAO == "digo_puxar_linha": NQ = 24; TOQUES = (0.10,); SOBE, DESCE = 0.18, 0.62
else: NQ = 60; TOQUES = (0.12, 0.58); SOBE, DESCE = 0.06, 0.22
preparar()
F = Vector((0, -1, 0)); U = Vector((0, 0, 1)); Lv = Vector((1, 0, 0))          # frente, cima, esquerda do Digo


def ss(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def toque(t, t0):
    x = (t - t0) % 1.0
    if x > SOBE + DESCE: return 0.0
    return ss(x / SOBE) if x < SOBE else 1.0 - ss((x - SOBE) / DESCE)


# medidas do jogador passadas para o Digo (braço do jogador 0,41 m; do Digo medido)
BRACO = (cab_rest("LeftForeArm") - cab_rest("LeftArm")).length + (cab_rest("LeftHand") - cab_rest("LeftForeArm")).length
ALCANCE = 0.39 * BRACO / 0.41
K = 0.145 / 0.165; X_ABA = 0.055 * K; R_EIXO = 0.012 * K; R_TAMBOR = 0.041 * K
HIP0 = cab_rest("Hips"); FRENTE_C = globals().get("FRENTE_C", 0.33)          # jogador 0,27; barriga do Digo é maior
C = Vector((HIP0.x, HIP0.y, 0)) + F * FRENTE_C + U * ((cab_rest("LeftArm").z + cab_rest("RightArm").z) * 0.5 - 0.24)   # centro do tambor
D_EIXO = X_ABA + 0.007 + 0.045 + 0.006                                      # aba + folga + meia mão + 6 mm (polegar fora da aba)
DIR_PIPA = (Quaternion(U, math.radians(-15)) @ (F * math.cos(math.radians(32)) + U * math.sin(math.radians(32)))).normalized()
PUXA = (-DIR_PIPA * 0.55 - U * 0.83).normalized()
GIROS = {}
ANG_E = globals().get("ANG_E", 50.0)                                   # jogador 30°; barriga do Digo pede dedos mais para baixo
CURVA_E = {"Thumb": (35, 30, 30), "Index": (55, 75, 40), "Middle": (60, 80, 45), "Ring": (65, 85, 45), "Pinky": (70, 85, 45)}   # mão esquerda fechada no eixo (conferida com o eixo de 2 cm)
_a0, _u, _np, _fd = pegada_cilindro("Left")
V_E = (_a0 + _np * 0.019 + _fd * 0.010) - R.data.bones["LeftHand"].head_local   # pulso → eixo da pegada (repouso)
CURVA_D = {"Thumb": (20, 25, 20), "Index": (40, 65, 40), "Middle": (55, 80, 50), "Ring": (60, 85, 55), "Pinky": (62, 85, 55)}   # CURVA_D do jogador: punho frouxo na linha
print("pegada esq", {k: tuple(round(x) for x in v) for k, v in CURVA_E.items()}, "| dir", {k: tuple(round(x) for x in v) for k, v in CURVA_D.items()})


def pose(q):
    zera()
    t = q / NQ
    puxa = 0.06 * sum(toque(t, t0) for t0 in TOQUES)
    girar("Hips", Quaternion(), Vector((0, 0, -0.012)))
    girar("Spine1", QX(1.5 + 12 * puxa))
    girar("Spine2", QX(1.5) @ QZ(4.0))                                     # ombro direito um pouco à frente (braço da linha)
    girar("Neck", QX(-14.0))                                               # olha para a pipa
    girar("Head", QX(-10.0) @ QZ(-4.0))
    for L, sx in LADOS:
        yz = YZ(L, -6.0); a0 = cab_rest(f"{L}Foot")
        perna(L, Vector((a0.x, a0.y, a0.z)) + yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")), 0.0, yz, pela_bola=True, chao_bola=0.045)
    bpy.context.view_layer.update()
    # mão esquerda no eixo do carretel (dedos para a frente e para baixo, palma por cima do eixo)
    y_t = (F * math.cos(math.radians(ANG_E)) - U * math.sin(math.radians(ANG_E))).normalized()
    p_t = (-U * math.cos(math.radians(ANG_E)) - F * math.sin(math.radians(ANG_E))).normalized()
    eixo = C + Lv * D_EIXO
    pulso_e = eixo - p_t * (R_EIXO + 0.021) - y_t * 0.055
    for _ in range(3):                                                     # o eixo do carretel cai na base dos dedos
        GIROS["Left"] = braco_torcao("Left", pulso_e, Vector((1.0, 0.35, -1.0)), y_t, p_t, ombro_sobe=1.5)
        pulso_e = pulso_para_eixo("Left", eixo, V_E)
    dobrar_dedos("Left", CURVA_E)
    # mão direita na linha: braço para a pipa, toques e balanço lateral
    bpy.context.view_layer.update()
    sh = cab("RightArm")
    lado = -Lv * 0.015 * math.sin(2 * math.pi * t)
    alvo_d = sh + DIR_PIPA * ALCANCE + PUXA * puxa + lado
    polo = -U * 0.30 - Lv * 0.25 - F * 0.05                                # cotovelo para baixo e para fora
    antebraco = (alvo_d - sh).normalized()
    palma = (Lv * 0.85 - U * 0.5); palma = (palma - antebraco * palma.dot(antebraco)).normalized()   # palma para dentro/baixo, polegar em cima (igual ao jogador)
    GIROS["Right"] = braco_torcao("Right", alvo_d, polo, antebraco, palma, ombro_sobe=1.5, mao_k=0.0)
    dobrar_dedos("Right", CURVA_D)
    bpy.context.view_layer.update()


zera()
n, pior, qp = invasao(pose, range(0, NQ, 2))
print(f"antebraço/mão a menos de 1,5 cm do corpo: {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
gravar(ACAO, pose, NQ)
lo, hi = lei_pe(NQ); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NQ):.1f} cm")
tor = {}
for qq in range(1, NQ + 1, 2):
    sc.frame_set(qq)
    for L, _ in LADOS:
        for nome_, pai, filho in (("ombro", f"{L}Shoulder", f"{L}Arm"), ("torção", f"{L}Arm", f"{L}ArmTwist"), ("antebraço", f"{L}ArmTwist", f"{L}ForeArm"), ("mão", f"{L}ForeArm", f"{L}Hand")):
            k_ = f"{L[0]} {nome_}"; tor[k_] = max(tor.get(k_, 0), giro_entre(pai, filho))
print("giro máximo (graus):", {k: round(v) for k, v in tor.items()})
sc.frame_set(1)
print("carretel (centro do tambor)", tuple(round(c, 3) for c in C), "pulso esq", tuple(round(c, 3) for c in cab("LeftHand")), "pulso dir", tuple(round(c, 3) for c in cab("RightHand")), "alcance", round(ALCANCE, 3))
