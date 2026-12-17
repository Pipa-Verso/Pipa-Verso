# COMEMORAR DO DIGO feito do zero (palmas no lugar dos socos: a mão não fecha) (09/10), base digo_lib. 78 quadros (2,6 s), começa e termina no parado.
# Agacha (antecipação), pula 12 cm com os dois braços para cima em V (tempo no ar pela física: 2·√(2h/g) ≈ 0,31 s),
# aterrissa dobrando os joelhos, dá dois socos no ar com o braço direito ("é isso!") e volta ao parado.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector, Matrix, Quaternion

NQ = 78; ABRE0 = 20.0; H = 0.12; G = 9.81; FPS = 30
T_AR = 2 * math.sqrt(2 * H / G) * FPS                  # quadros no ar (~9,4)
DECOLA = 16; POUSA = DECOLA + T_AR
preparar()


def suave(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def altura(q):
    if DECOLA <= q <= POUSA:
        t = (q - DECOLA) / FPS; v0 = math.sqrt(2 * G * H); return v0 * t - 0.5 * G * t * t
    return 0.0


def agacha(q):
    a = 0.075 * suave((q - 3) / 10) * (1 - suave((q - 12) / 4))                  # antecipação
    b = 0.08 * suave((q - POUSA) / 3) * (1 - suave((q - POUSA - 4) / 12))       # amortece a queda
    return a + b


CORR = {}; ALVO = {}


def pose_base(q):
    zera()
    z = altura(q); ag = agacha(q); no_ar = DECOLA < q < POUSA
    alto = suave((q - 8) / 10) * (1 - suave((q - (POUSA + 6)) / 8))              # braços em V
    socos = suave((q - (POUSA + 8)) / 6) * (1 - suave((q - 68) / 9))            # braço direito nos socos
    s_bat = sum(math.exp(-((q - c) / 1.8) ** 2) for c in (POUSA + 14, POUSA + 22, POUSA + 30))     # 3 palmas
    inclina = 10.0 * ag / 0.08
    girar("Hips", QX(inclina * 0.6), Vector((0, 0.02 * ag / 0.08, -0.012 - ag + z)))
    for n, k in (("Spine", 0.3), ("Spine1", 0.3), ("Spine2", 0.4)):
        girar(n, QX(inclina * k - 4.0 * alto * k) @ QZ(-6.0 * socos * k) @ QY(-3.0 * socos * k))
    girar("Neck", QX(-3.0 * alto))
    girar("Head", QX(-8.0 * alto + 4.0 * s_bat) @ QZ(-3.0 * socos))
    for L, sx in LADOS:
        yz = YZ(L, -6.0); a0 = cab_rest(f"{L}Foot"); base = Vector((0.115 * sx, a0.y, a0.z))
        if no_ar:
            perna_livre(L, base + Vector((0, 0, z)), 14.0 * math.sin(math.pi * (q - DECOLA) / T_AR), yz)
        else:
            perna(L, base + yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")), 0.0, yz, pela_bola=True, chao_bola=0.045)
    for L, sx in LADOS:
        dV = Vector((sx * 0.50, -0.12, 0.86)).normalized()                       # braço para cima em V
        d0 = Matrix.Rotation(-math.radians(ABRE0) * sx, 3, 'Y') @ Vector((0, 0, -1))
        eixo0 = d0.cross(FRENTE).normalized(); f0 = Matrix.Rotation(math.radians(14), 3, eixo0) @ d0
        if f0.y > d0.y: f0 = Matrix.Rotation(math.radians(-14), 3, eixo0) @ d0
        al = max(alto, socos)                                                     # V vai direto para as palmas
        d = (Quaternion().slerp(d0.rotation_difference(dV), al) @ d0) if al > 0 else d0
        fd = f0.lerp(d, min(1.0, al * 1.4)).normalized() if al > 0 else f0      # sobe esticado
        palma = Vector((-sx, 0, 0)).lerp(Vector((0, -1, 0)), al).normalized()
        if socos > 0:
            # palmas na frente do peito: cotovelo ao lado do corpo, mãos se encontram no meio a cada batida
            bpy.context.view_layer.update()
            om = cab(f"{L}Arm"); la = (cab_rest(f"{L}ForeArm") - cab_rest(f"{L}Arm")).length; lf = (cab_rest(f"{L}Hand") - cab_rest(f"{L}ForeArm")).length
            pulso = Vector((sx * (0.035 + 0.17 * (1 - min(1.0, s_bat))), -0.37, 1.07)) + CORR.get(L, Vector())      # palmas se encontram no meio
            v = pulso - om; dd = min(v.length, (la + lf) * 0.999); u = v.normalized()
            ca = (la * la + dd * dd - lf * lf) / (2 * la * dd); sa = math.sqrt(max(0.0, 1 - ca * ca))
            polo = Vector((sx * 0.6, 0.2, -1.0)); polo = (polo - u * polo.dot(u)).normalized()         # cotovelo para fora e para baixo
            cotov = om + la * (ca * u + sa * polo)
            dS = (cotov - om).normalized(); fS = (om + u * dd - cotov).normalized()
            def via(v0, v1, k, meio):
                if k < 0.5: return Quaternion().slerp(v0.rotation_difference(meio), k * 2) @ v0
                return Quaternion().slerp(meio.rotation_difference(v1), (k - 0.5) * 2) @ meio
            if q < 50:                                                   # entrando: do V passa pela FRENTE (sem abrir em T)
                meio = Vector((sx * 0.25, -0.85, 0.45)).normalized()
                d = via(dV, dS, socos, meio); fd = via(dV, fS, socos, meio)
            else:                                                        # saindo: das palmas desce para o parado
                d = Quaternion().slerp(d0.rotation_difference(dS), socos) @ d0; fd = Quaternion().slerp(f0.rotation_difference(fS), socos) @ f0
            maoS = Vector((-sx * 0.25, -1.0, 0.25)).normalized()                    # dedos para a frente e para o meio
            palma = palma.lerp(Vector((-sx, -0.2, 0.15)).normalized(), socos).normalized()
        hd = fd if socos == 0 else fd.lerp(maoS, socos).normalized()
        braco(L, 0, 0, 0, ombro_sobe=1.5 + 7.0 * alto, braco_dir=d, ante_dir=fd, mao_dir=hd, palma=palma)
        if socos > 0: ALVO[L] = pulso
    bpy.context.view_layer.update()


def pose(q):
    CORR.clear()
    for _ in range(3):                                   # corrige o alvo do pulso pelo erro medido (ombro e cadeia mexem antes)
        ALVO.clear(); pose_base(q); bpy.context.view_layer.update()
        if not ALVO: return
        for L, _s in LADOS:
            if L in ALVO: CORR[L] = CORR.get(L, Vector()) + (ALVO[L] - CORR.get(L, Vector()) - cab(f"{L}Hand"))


n, pior, qp = invasao(pose, range(0, NQ, 2))
print(f"antebraço/mão a menos de 1,5 cm do corpo: {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
gravar("digo_comemorar", pose, NQ - 1, ciclo=False)
lo, hi = lei_pe(NQ - 1); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NQ - 1):.1f} cm; tempo no ar {T_AR:.1f} quadros")
