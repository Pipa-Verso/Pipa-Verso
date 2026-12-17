# FRUSTRADO DO DIGO feito do zero (09/10), base digo_lib. 96 quadros (3,2 s): quando perde a disputa (pipa cortada).
# Olha para cima (a pipa indo embora), recua meio passo, põe as mãos na cintura (mãos na cabeça não ficam boas sem dedos),
# balança a cabeça "não", suspira e os ombros caem. Termina abatido (a animação toca uma vez e segura o último quadro).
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
    cabeca_m = suave((q - 22) / 14)                      # mãos na cintura (ficam até o fim)
    bate = 0.0                                            # (tapa nas coxas tirado: abria os cotovelos)
    abatido = suave((q - 70) / 18)
    nao = math.sin(2 * math.pi * (q - 44) / 14) * jan(q, 44, 78, 4, 6)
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
            braco(L, ABRE0, 2.0, 12.0, ombro_sobe=1.5)
            bpy.context.view_layer.update(); p0 = cab(f"{L}Hand")
            S, nS = ponto_cabeca(sx)
            f = Vector((0, -0.75, -0.65)); f = (f - nS * f.dot(nS)).normalized()          # dedos para a frente e para baixo, polegar atrás
            pulso_c = S + nS * 0.03 - f * 0.07                                             # centro da palma na lateral da cintura
            fora = Vector((sx * 0.07, -0.03, 0.0)) * math.sin(math.pi * cabeca_m) * (cabeca_m < 0.999)   # vem por fora, sem raspar no corpo
            pulso = p0.lerp(pulso_c, cabeca_m) + fora
            hd = (cab(f"{L}Hand") - cab(f"{L}ForeArm")).normalized().lerp(f, cabeca_m).normalized()
            pal = Vector((-sx, 0, 0)).lerp(-nS, cabeca_m).normalized()
            polo = Vector((sx, 0.55, 0.0))                                                 # cotovelos para fora e um pouco para trás
            for _ in range(7):                                                             # encosta sem entrar na cabeça
                braco_ik(L, pulso, polo, hd, pal, ombro_sobe=1.5 + 2.0 * cabeca_m - 3.0 * abatido)
                if cabeca_m < 0.3: break
                pen, nr = penetracao(MAOS[L], CABECA)
                alvo_gap = 0.004 * cabeca_m + 0.10 * (1 - cabeca_m)                      # encostada (4 mm) quando chega
                if abs(-pen - alvo_gap) < 0.0015: break
                pulso = pulso + nS * (pen + alvo_gap)
            FOLGA[L] = min(FOLGA.get(L, 9), -pen if cabeca_m >= 0.3 else 9)
        elif bate > 0.001:
            bpy.context.view_layer.update()
            braco(L, ABRE0, 2.0, 12.0, ombro_sobe=1.5)
            bpy.context.view_layer.update(); p0 = cab(f"{L}Hand")
            coxa = Vector((sx * 0.215, -0.04, 0.66))
            braco_ik(L, p0.lerp(coxa, bate), Vector((sx, 0.4, 0.2)), Vector((0, -0.25, -1)).normalized(), Vector((-sx, 0, 0)), ombro_sobe=1.5)
        else:
            braco(L, ABRE0, 2.0 + 4.0 * abatido, 10.0 + 3 * resp, ombro_sobe=1.5 - 3.0 * abatido, ombro_frente=-3.0 * abatido)
    bpy.context.view_layer.update()


MAOS = {"Left": None, "Right": None}; CABECA = None; FOLGA = {}; ALT_CINTURA = 0.80


def ponto_cabeca(sx):
    """ponto da superfície da cabeça em cima-ao-lado (direção n0 a partir do centro do crânio) e a normal dele"""
    bpy.context.view_layer.update()
    co, no = malha_atual()
    hc = Vector((0, cab("Hips").y, ALT_CINTURA))
    n0 = Vector((sx * 1.0, 0.12, 0.0)).normalized()
    v = co[CABECA] - np.array(hc); dist = np.linalg.norm(v, axis=1); cosang = (v @ np.array(n0)) / np.maximum(dist, 1e-6)
    cand = np.nonzero(cosang > np.cos(math.radians(9)))[0]
    k = cand[np.argmax(dist[cand])] if len(cand) else np.argmax(cosang)
    i = CABECA[k]; return Vector(co[i]), Vector(no[i]).normalized()


def fd_mao(L, mao, k):
    bpy.context.view_layer.update()
    fd = (cab(f"{L}Hand") - cab(f"{L}ForeArm")).normalized()
    return fd.lerp(mao, k).normalized()


MAOS["Left"] = L_._verts(["LeftHand"], 2); MAOS["Right"] = L_._verts(["RightHand"], 2); CABECA = L_._verts(["Hips", "Spine", "Spine1"], 2)
toque = lambda q: q >= 26          # contato intencional: mãos na cabeça e nas coxas
n, pior, qp = invasao(pose, range(0, NQ, 2), toque_ok=toque)
print(f"antebraço/mão a menos de 1,5 cm do corpo (fora dos toques): {n} pontos (pior {100 * pior:.1f} cm no quadro {qp})")
FOLGA.clear()
gravar("digo_frustrado", pose, NQ - 1, ciclo=False)
print("menor folga mão-cabeça (cm):", {k: round(100 * v, 2) for k, v in FOLGA.items()})
lo, hi = lei_pe(NQ - 1); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei 20/35]")
print(f"sola mais baixa: {100 * chao(NQ - 1):.1f} cm")
