# FRUSTRADO DO DIGO feito do zero (09/10), base digo_lib. 96 quadros (3,2 s): quando perde a disputa (pipa cortada).
# Olha para cima (a pipa indo embora), recua meio passo, leva as duas mãos à cabeça, solta os braços batendo nas coxas,
# ombros caem, cabeça baixa balançando "não". Termina abatido (a animação toca uma vez e segura o último quadro).
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix, Quaternion

NQ = 96; ABRE0 = 20.0
preparar()


def suave(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def jan(q, a, b, s=8, d=8): return suave((q - a) / s) * (1 - suave((q - b) / d))


def pose(q):
    zera()
    olha_cima = jan(q, 2, 34, 8, 12)
    cabeca_m = jan(q, 12, 50, 10, 6)                     # mãos na cabeça
    bate = 0.0                                            # (tapa nas coxas tirado: abria os cotovelos)
    abatido = suave((q - 52) / 14)
    nao = math.sin(2 * math.pi * (q - 62) / 14) * jan(q, 62, 92, 4, 6)
    recua = suave((q - 4) / 10)
    resp = math.sin(2 * math.pi * q / 45)
    # corpo: arqueia para trás olhando a pipa, depois desaba para a frente
    girar("Hips", QX(-3.0 * olha_cima + 5.0 * abatido) @ QY(-2.0), Vector((0.012, 0.03 * recua, -0.012 - 0.015 * abatido + 0.003 * resp)))
    for n, k in (("Spine", 0.3), ("Spine1", 0.35), ("Spine2", 0.35)):
        girar(n, QX(-6.0 * olha_cima * k + 9.0 * abatido * k - 4.0 * cabeca_m * k) @ QY(-1.0 * k))
    girar("Neck", QX(-10.0 * olha_cima + 10.0 * abatido) @ QZ(4.0 * nao))
    girar("Head", QX(-18.0 * olha_cima + 14.0 * abatido + 3.0 * cabeca_m) @ QZ(10.0 * nao) @ QY(3.0 * cabeca_m))
    for L, sx in LADOS:
        yz = YZ(L, -6.0); a0 = cab_rest(f"{L}Foot")
        y_ = a0.y + (0.10 * recua if L == "Right" else 0.0)                  # pé direito recua meio passo
        perna(L, Vector((0.115 * sx, y_, a0.z)) + yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")), 0.0, yz, pela_bola=True, chao_bola=0.045)
    for L, sx in LADOS:
        # repouso → mãos na cabeça → bate nas coxas → braços pendurados (abatido)
        d0 = Matrix.Rotation(-math.radians(ABRE0 - 6 * abatido) * sx, 3, 'Y') @ Vector((0, 0, -1))
        eixo0 = d0.cross(FRENTE).normalized(); f0 = Matrix.Rotation(math.radians(10), 3, eixo0) @ d0
        if f0.y > d0.y: f0 = Matrix.Rotation(math.radians(-10), 3, eixo0) @ d0
        if cabeca_m > 0.001:
            bpy.context.view_layer.update()
            hc = cab("Head")
            pulso = hc + Vector((sx * 0.13, 0.04, 0.12))                       # pulso ao lado de cima da cabeça
            pulso = cab(f"{L}Hand").lerp(pulso, 1.0) if cabeca_m >= 0.999 else None
            # interpola a partir do braço solto
            braco(L, ABRE0, 2.0, 12.0, ombro_sobe=1.5)
            bpy.context.view_layer.update(); p0 = cab(f"{L}Hand")
            pc = hc + Vector((sx * 0.085, -0.05, 0.19))                          # pulso em cima da cabeça, um pouco à frente
            alvo = p0.lerp(pc, cabeca_m) + Vector((sx * 0.12, -0.10, 0)) * math.sin(math.pi * cabeca_m) * (cabeca_m < 0.999)
            mao = Vector((-sx * 0.75, 0.45, 0.25)).normalized()                  # dedos deitados por cima da cabeça
            braco_ik(L, alvo, Vector((sx, 0.3, -0.2)), fd_mao(L, mao, cabeca_m), Vector((0, 0.1, -1.0)).lerp(Vector((-sx, 0, 0)), 1 - cabeca_m).normalized(),
                     ombro_sobe=1.5 + 10.0 * cabeca_m)
        elif bate > 0.001:
            bpy.context.view_layer.update()
            braco(L, ABRE0, 2.0, 12.0, ombro_sobe=1.5)
            bpy.context.view_layer.update(); p0 = cab(f"{L}Hand")
            coxa = Vector((sx * 0.215, -0.04, 0.66))
            braco_ik(L, p0.lerp(coxa, bate), Vector((sx, 0.4, 0.2)), Vector((0, -0.25, -1)).normalized(), Vector((-sx, 0, 0)), ombro_sobe=1.5)
        else:
            braco(L, ABRE0, 2.0 + 4.0 * abatido, 10.0 + 3 * resp, ombro_sobe=1.5 - 3.0 * abatido, ombro_frente=-3.0 * abatido)
    bpy.context.view_layer.update()


def fd_mao(L, mao, k):
    bpy.context.view_layer.update()
    fd = (cab(f"{L}Hand") - cab(f"{L}ForeArm")).normalized()
    return fd.lerp(mao, k).normalized()


toque = lambda q: 16 <= q <= 54          # contato intencional: mãos na cabeça e nas coxas
n, pior, qp = invasao(pose, range(0, NQ, 2), toque_ok=toque)
print(f"antebraço/mão a menos de 1,5 cm do corpo (fora dos toques): {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
gravar("digo_frustrado", pose, NQ - 1, ciclo=False)
lo, hi = lei_pe(NQ - 1); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NQ - 1):.1f} cm")
