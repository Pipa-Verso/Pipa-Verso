# PUXAR_LINHA DO DIGO feito do zero (11/10), da pose do pipa_parado (troca suave entre as duas no jogo). Loop de 24 quadros
# (0,8 s): puxada rápida (8 quadros) das duas mãos para trás e para baixo ao longo da linha, tronco inclina para trás e os
# joelhos cedem; volta mais devagar.
# Carretel (lata) na mão direita na frente da barriga: dedos para o meio, palma para o corpo, polegar para a frente e para
# cima, então o eixo do carretel (polegar→mindinho, Objetos.CarretelNaMao) aponta para a pipa. A mão esquerda vai à frente
# guiando a linha, com toquinhos na linha. Olha a pipa no alto; troca o peso devagar e respira.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix, Quaternion

NQ = 24
preparar()


def suave(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


TOQUES = ()


def toque(q):
    return sum(math.exp(-((q - c) / 2.5) ** 2) for c in TOQUES)


GIROS = {}


def puxa(q):
    q = q % NQ
    return suave(q / 8.0) if q < 8 else 1.0 - suave((q - 8) / 16.0)


LINHA = Vector((0, -0.75, 0.66)).normalized()


def pose(q):
    zera()
    p = puxa(q)
    w = 2 * math.pi * q / NQ * 0                         # sem troca de peso no ciclo curto
    peso = math.sin(w)                                   # troca de peso: + perna esquerda
    resp = math.sin(2 * w)
    tq = toque(q)
    olhar_lado = 6.0 * math.sin(w + 0.8); olhar_cima = 2.5 * math.sin(2 * w + 1.3)
    girar("Hips", QX(-5.0 * p) @ QZ(2.0 * peso) @ QY(-2.5 * peso), Vector((0.018 * peso, 0.025 * p, -0.016 - 0.012 * p)))
    for n, k in (("Spine", 0.3), ("Spine1", 0.3), ("Spine2", 0.4)):
        girar(n, QX(-2.0 * k - 10.0 * p * k) @ QY(1.5 * peso * k) @ QZ(-4.0 * k - 3.0 * p * k))
    girar("Neck", QX(-8.0 - 0.4 * olhar_cima) @ QZ(0.4 * olhar_lado))
    girar("Head", QX(-14.0 - olhar_cima + 5.0 * p) @ QZ(0.6 * olhar_lado + 3.0) @ QY(-1.5 * peso))
    for L, sx in LADOS:
        yz = YZ(L, -6.0); a0 = cab_rest(f"{L}Foot")
        y_ = a0.y + (-0.05 if L == "Left" else 0.04)                     # pé esquerdo um pouco à frente
        perna(L, Vector((0.125 * sx, y_, a0.z)) + yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")), 0.0, yz, pela_bola=True, chao_bola=0.045)
    bpy.context.view_layer.update()
    # mão direita: carretel na frente da barriga
    sxr = -1
    pulso_d = Vector((-0.10, -0.25, 0.98)) + (-LINHA * 0.06 + Vector((-0.05, 0, -0.07))) * p
    dedos_d = Vector((0.55, -0.75, -0.25)).normalized()                  # mão em pé segurando a lata: dedos para a frente e o meio
    palma_d = Vector((1.0, 0.1, 0.15)); palma_d = (palma_d - dedos_d * palma_d.dot(dedos_d)).normalized()   # palma para o meio
    GIROS["Right"] = braco_torcao("Right", pulso_d, Vector((sxr * 1.0, 0.25, -0.6)), dedos_d, palma_d, ombro_sobe=1.5, ombro_frente=-3.0)
    # mão esquerda: à frente, guiando a linha, toquinhos para baixo e para trás
    pulso_e = Vector((0.05, -0.41, 1.11)) + (-LINHA * 0.25 + Vector((0.04, 0, -0.04))) * p
    dedos_e = Vector((-0.15, -0.95, 0.15)).normalized()                 # dedos para a frente, ao longo da linha
    palma_e = Vector((-0.35, 0.0, -1.0)); palma_e = (palma_e - dedos_e * palma_e.dot(dedos_e)).normalized()   # palma para baixo
    GIROS["Left"] = braco_torcao("Left", pulso_e, Vector((1.0, 0.1, -0.7)), dedos_e, palma_e, ombro_sobe=2.0, ombro_frente=-6.0)
    bpy.context.view_layer.update()


n, pior, qp = invasao(pose, range(0, NQ, 3))
print(f"antebraço/mão a menos de 1,5 cm do corpo: {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
gravar("digo_puxar_linha", pose, NQ)
lo, hi = lei_pe(NQ); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NQ):.1f} cm")
tor = {}
for qq in range(1, NQ + 1, 4):
    sc.frame_set(qq)
    for L, _ in LADOS:
        for nome_, pai, filho in (("ombro", f"{L}Shoulder", f"{L}Arm"), ("torção", f"{L}Arm", f"{L}ArmTwist"), ("antebraço", f"{L}ArmTwist", f"{L}ForeArm"), ("mão", f"{L}ForeArm", f"{L}Hand")):
            k_ = f"{L[0]} {nome_}"; tor[k_] = max(tor.get(k_, 0), giro_entre(pai, filho))
print("giro máximo (graus):", {k: round(v) for k, v in tor.items()})
sc.frame_set(1)
print("carretel: pulso dir", tuple(round(c, 3) for c in cab("RightHand")), "| pulso esq", tuple(round(c, 3) for c in cab("LeftHand")))
