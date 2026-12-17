# FALAR DO DIGO feito do zero (09/10), base digo_lib. Loop de 180 quadros (6 s) para as conversas.
# Gestos: mão direita explica com 2 batidas; as duas mãos se abrem ("tipo assim"); dá de ombros; mão esquerda aponta de leve.
# Braços sobem pelo cotovelo para a frente, palmas para cima; a cabeça acena nas batidas e vira para quem ouve.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix

NQ = 180; ABRE0 = 20.0
preparar()


def suave(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def janela(q, a, b, sobe=12, desce=14):
    """0 fora, 1 dentro, com subida/descida suaves"""
    return suave((q - a) / sobe) * suave((b - q) / desce)


# gestos: (início, fim, lado, abertura°, braço à frente°, cotovelo°, palma para cima 0..1)
GESTOS = [(18, 66, "Right", 26, 22, 78, 1.0),
          (78, 128, "Right", 34, 16, 62, 1.0), (78, 128, "Left", 34, 16, 62, 1.0),
          (140, 172, "Left", 28, 20, 70, 0.6)]
BATIDAS = [32, 46, 96, 112, 154]                 # quadros com acento (mão desce um pouco e a cabeça acena)


def batida(q):
    return sum(math.exp(-((q - b) / 3.2) ** 2) for b in BATIDAS)


def pose(q):
    zera()
    resp = math.sin(2 * math.pi * q / NQ * 2)
    p = 0.6 + 0.3 * math.sin(2 * math.pi * q / NQ)                       # peso mais na esquerda, mexendo devagar
    bt = batida(q)
    ombros = janela(q, 130, 146, 5, 6)                                    # dá de ombros
    girar("Hips", QZ(2.0 * p) @ QY(-3.0 * p), Vector((0.02 * p, 0, -0.014 - 0.005 * p + 0.002 * resp)))
    vira = 8.0 * math.sin(2 * math.pi * q / NQ + 0.6)                    # o peito vira para quem ouve
    for n, k in (("Spine", 0.2), ("Spine1", 0.3), ("Spine2", 0.5)):
        girar(n, QZ(vira * k) @ QY(-1.5 * p * k) @ QX(1.5 + 1.0 * bt * (n == "Spine2")))
    girar("Neck", QZ(0.4 * vira) @ QX(2.0 * bt))
    girar("Head", QZ(0.6 * vira + 4.0 * math.sin(2 * math.pi * q / 60)) @ QY(3.0 * math.sin(2 * math.pi * q / 90) - 4.0 * ombros)
          @ QX(1.0 + 5.0 * bt + 1.0 * resp - 3.0 * ombros))
    for L, sx in LADOS:
        yz = YZ(L, -6.0); a0 = cab_rest(f"{L}Foot")
        perna(L, Vector((0.115 * sx, a0.y, a0.z)) + yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")), 0.0, yz, pela_bola=True, chao_bola=0.045)
    for L, sx in LADOS:
        k = 0.0; abre, frente, cot, cima = ABRE0, 2.0, 14.0, 0.0
        for a, b, lado, ab, fr, co, pc in GESTOS:
            if lado != L: continue
            j = janela(q, a, b)
            if j > k: k = j; abre, frente, cot, cima = ab, fr, co, pc
        bt_l = bt * k
        abre_ = ABRE0 + (abre - ABRE0) * k
        frente_ = 2.0 + (-frente - 2.0) * k
        cot_ = 14.0 + (cot - 14.0) * k - 14.0 * bt_l + 3.0 * resp
        palma = Vector((-sx, 0, 0)).lerp(Vector((sx * 0.25, -0.2, 1.0)).normalized(), suave(k * cima * 1.2)).normalized()
        braco(L, abre_, frente_, cot_, ombro_frente=-3.0 * k, ombro_sobe=1.5 + 8.0 * ombros + 2.0 * k,
              mao_solta=-10.0 * k + 6.0 * bt_l, palma=palma)
    bpy.context.view_layer.update()


n, pior, qp = invasao(pose, range(0, NQ, 3))
print(f"antebraço/mão a menos de 1,5 cm do corpo: {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
gravar("digo_falar", pose, NQ)
lo, hi = lei_pe(NQ); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NQ):.1f} cm")
