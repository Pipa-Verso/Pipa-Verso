# ACENAR DO DIGO feito do zero (09/10), base digo_lib. 66 quadros (2,2 s), começa e termina na pose de parado.
# Peso vai para a perna esquerda, ombro direito sobe, braço direito sobe pelo lado, antebraço em pé, palma para a frente,
# 3 balanços da mão/antebraço (o cotovelo fica quase parado), cabeça inclina e acompanha, sorriso só no corpo.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix, Quaternion

NQ = 66; SOBE = (0, 14); ONDA = (14, 50); DESCE = (50, 66); ABRE = 20.0
preparar()


def suave(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def env(q):
    if q <= SOBE[1]: return suave((q - SOBE[0]) / (SOBE[1] - SOBE[0]))
    if q <= DESCE[0]: return 1.0
    return 1.0 - suave((q - DESCE[0]) / (DESCE[1] - DESCE[0]))


def pose(q):
    zera(); e = env(q)
    onda = math.sin(2 * math.pi * 3 * max(0.0, min(1.0, (q - ONDA[0]) / (ONDA[1] - ONDA[0])))) if ONDA[0] <= q <= ONDA[1] else 0.0
    onda *= suave((q - ONDA[0]) / 4) * suave((ONDA[1] - q) / 4) if ONDA[0] <= q <= ONDA[1] else 0
    resp = math.sin(2 * math.pi * q / 66 * 0.7)
    # quadril: peso na perna esquerda (o braço direito sobe)
    p = 0.35 + 0.65 * e
    girar("Hips", QZ(-2.5 * e) @ QY(-3.0 * p), Vector((0.022 * p, 0, -0.012 - 0.006 * p)))
    for n, kr, lean in (("Spine", 0.5, 1.5), ("Spine1", 0.2, 1.5), ("Spine2", -0.6, 1.0)):
        girar(n, QZ(4.0 * e * (n == "Spine2")) @ QY(-3.0 * p * kr + (-3.5 * e if n == "Spine2" else 0)) @ QX(lean - 2.0 * e * (n == "Spine2")))
    girar("Neck", QZ(-3.0 * e) @ QY(4.0 * e) @ QX(-1.0 * e))
    girar("Head", QZ(-5.0 * e + 1.5 * onda) @ QY(7.0 * e + 1.0 * onda) @ QX(1.0 - 3.0 * e + 1.5 * resp))
    for L, sx in LADOS:
        yz = YZ(L, -6.0); a0 = cab_rest(f"{L}Foot")
        perna(L, Vector((0.115 * sx, a0.y, a0.z)) + yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")), 0.0, yz, pela_bola=True, chao_bola=0.045)
    # braço esquerdo solto (como parado)
    braco("Left", ABRE, 2.0, 14 + 3 * resp, ombro_sobe=1.5)
    # braço direito: do parado até o aceno, por direções no mundo (mistura suave)
    sx = -1
    d0 = Matrix.Rotation(-math.radians(ABRE) * sx, 3, 'Y') @ Vector((0, 0, -1)); d0 = Matrix.Rotation(math.radians(2.0), 3, 'X') @ d0
    eixo0 = d0.cross(FRENTE).normalized(); f0 = Matrix.Rotation(math.radians(14), 3, eixo0) @ d0
    if f0.y > d0.y: f0 = Matrix.Rotation(math.radians(-14), 3, eixo0) @ d0
    # sobe RETO: braço esticado girando pelo lado, do parado até o alto; só no fim o cotovelo dobra para acenar
    d1 = Vector((-0.55, -0.20, 0.81)).normalized()
    d = Quaternion().slerp(d0.rotation_difference(d1), e) @ d0 if e > 0 else d0
    dobra = suave((e - 0.75) / 0.25)                                       # cotovelo só dobra perto do topo
    f1 = Vector((-0.12 + 0.40 * onda, -0.18, 1.0)).normalized()
    reto = f0 if e == 0 else d.copy()
    if e < 0.15: reto = f0.lerp(d, e / 0.15).normalized()                 # sai da leve dobra do parado e estica
    fd = reto.lerp(f1, dobra).normalized()
    hd = fd.lerp((f1 + Vector((0.25 * onda, 0, 0))).normalized(), dobra).normalized()
    palma = Vector((1.0, 0, 0)).lerp(Vector((0, -1, 0)), suave(e * 1.5 - 0.3)).normalized()   # de para dentro → para a frente
    braco("Right", 0, 0, 0, ombro_frente=-4.0 * e, ombro_sobe=1.5 + 9.0 * e, braco_dir=d, ante_dir=fd, mao_dir=hd, palma=palma)
    bpy.context.view_layer.update()


n, pior, qp = invasao(pose, range(0, NQ, 2))
print(f"antebraço/mão a menos de 1,5 cm do corpo: {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
gravar("digo_acenar", pose, NQ - 1, ciclo=False)
lo, hi = lei_pe(NQ - 1); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NQ - 1):.1f} cm")
