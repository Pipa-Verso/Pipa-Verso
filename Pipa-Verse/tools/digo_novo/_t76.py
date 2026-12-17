PREF_T="76"
QT=50
OMBRO=20.0
N0=(0.55,0.0,0.83)
FZ=0.0
POLO=(-0.3,0.0)
CAB_FR=12
PESC_FR=6
PRON=85.0
BUSCA_COTOV=False
# FRUSTRADO DO DIGO feito do zero (09/10), base digo_lib. 96 quadros (3,2 s): quando perde a disputa (pipa cortada).
# Olha para cima (a pipa indo embora), recua meio passo, leva as duas mãos à cabeça (encostadas, sem entrar),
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


ANG_ANT = {}; GIRO_BRACO = globals().get('GIRO_BRACO', False); PRON = globals().get('PRON', 40.0); PESO_POLO = globals().get('PESO_POLO', 0.3); DESC = {}; GIRO_B = {}; PED = {}
GIRO_FRAC = globals().get('GIRO_FRAC', 0.5); BUSCA_COTOV = globals().get('BUSCA_COTOV', False)
PALMA_R = Vector((0, 0, -1))                                  # no repouso (T) a palma olha para baixo = eixo da dobra do cotovelo


def braco_sem_torcao(L, pulso, polo, mao_dir, palma, ombro_sobe=1.5, iter=3, mao_k=1.0):
    """IK de 2 ossos onde o BRAÇO gira (o cotovelo dobra no plano dele), o antebraço só prona/supina (até 85°)
    e a mão só dobra no pulso, sem girar: nada de torção na malha do cotovelo e do pulso."""
    sx = 1 if L == "Left" else -1
    alvo = pulso.copy()
    for _ in range(iter):
        bpy.context.view_layer.update()
        vs = cab_rest(f"{L}Arm") - cab_rest(f"{L}Shoulder"); vs = Matrix.Rotation(math.radians(-ombro_sobe * sx), 3, 'Y') @ vs
        apontar(f"{L}Shoulder", vs); bpy.context.view_layer.update()
        om = cab(f"{L}Arm"); la = (cab_rest(f"{L}ForeArm") - cab_rest(f"{L}Arm")).length; lf = (cab_rest(f"{L}Hand") - cab_rest(f"{L}ForeArm")).length
        v = alvo - om; dd = min(v.length, (la + lf) * 0.999); u = v.normalized()
        ca = (la * la + dd * dd - lf * lf) / (2 * la * dd); sa = math.sqrt(max(0.0, 1 - ca * ca))
        p = (polo - u * polo.dot(u)).normalized()
        if BUSCA_COTOV and not GIRO_BRACO:                # cotovelo onde o braço, SEM girar, já dobra na direção certa
            yr_ = (rest_w(f"{L}Arm").to_3x3() @ Vector((0, 1, 0))).normalized()
            e1 = p; e2 = u.cross(p).normalized(); melhor = None
            for kphi in range(-36, 36):
                phi = math.radians(kphi * 5); pp = e1 * math.cos(phi) + e2 * math.sin(phi)
                cv = om + la * (ca * u + sa * pp); d_ = (cv - om).normalized(); f_ = (om + u * dd - cv).normalized()
                hb = yr_.rotation_difference(d_).to_matrix() @ PALMA_R; hb = (hb - d_ * hb.dot(d_)).normalized()
                hq = sx * d_.cross(f_)
                if hq.length < 1e-4: continue
                desc = math.degrees(hb.angle(hq.normalized()))
                n0_ = d_.rotation_difference(f_).to_matrix() @ hb; n0_ = (n0_ - f_ * n0_.dot(f_)).normalized()
                pw_ = palma - f_ * palma.dot(f_)
                pr = math.degrees(n0_.angle(pw_.normalized())) if pw_.length > 1e-3 else 0.0
                custo = desc + 2.0 * max(0.0, pr - PRON) + 0.3 * pr + PESO_POLO * abs(kphi * 5)
                if melhor is None or custo < melhor[0]: melhor = (custo, pp, desc)
            p = melhor[1]; DESC[L] = melhor[2]
        cotov = om + la * (ca * u + sa * p)
        d = (cotov - om).normalized(); fd = (om + u * dd - cotov).normalized()
        dob = sx * d.cross(fd)
        apontar(f"{L}Arm", d)                             # o braço só aponta (manga do ombro sem torção)
        if dob.length > 1e-3: orientar(f"{L}ArmTwist", d, PALMA_R, dob)   # o osso de torção leva o giro, aos poucos até o cotovelo
        else: apontar(f"{L}ArmTwist", d)
        bpy.context.view_layer.update()
        n_braco = ((mw @ PB[f"{L}ArmTwist"].matrix).to_3x3().normalized() @ rest_w(f"{L}ArmTwist").to_3x3().normalized().inverted()) @ PALMA_R
        n0 = d.rotation_difference(fd).to_matrix() @ n_braco; n0 = (n0 - fd * n0.dot(fd)).normalized()
        pw = (palma - fd * palma.dot(fd))
        ang = 0.0
        if pw.length > 1e-3:
            pw.normalize(); ang = math.degrees(n0.angle(pw)) * (1 if n0.cross(pw).dot(fd) > 0 else -1)
        PED[L] = ang
        if abs(ang) > 140 and L in ANG_ANT: ang = math.copysign(PRON, ANG_ANT[L])   # quase oposto: mantém o lado (sem estalo)
        ang = max(-PRON, min(PRON, ang)); ANG_ANT[L] = ang
        nf = Matrix.Rotation(math.radians(ang), 3, fd) @ n0
        orientar(f"{L}ForeArm", fd, PALMA_R, nf)
        hd = fd.lerp(mao_dir.normalized(), mao_k).normalized(); nh = fd.rotation_difference(hd).to_matrix() @ nf
        orientar(f"{L}Hand", hd, PALMA_R, nh)
        bpy.context.view_layer.update()
        alvo = alvo + (pulso - cab(f"{L}Hand"))


def pose(q):
    zera()
    olha_cima = jan(q, 2, 34, 8, 12)
    cabeca_m = jan(q, 12, 62, 12, 12)                    # mãos na cabeça (sobem 12→24, ficam até 62, descem até 74)
    abatido = suave((q - 66) / 16)
    nao = math.sin(2 * math.pi * (q - 38) / 16) * jan(q, 38, 60, 4, 6)
    recua = suave((q - 4) / 10)
    resp = math.sin(2 * math.pi * q / 45)
    # corpo: arqueia para trás olhando a pipa, depois desaba para a frente
    girar("Hips", QX(-3.0 * olha_cima + 5.0 * abatido) @ QY(-2.0), Vector((0.012, 0.03 * recua, -0.012 - 0.015 * abatido + 0.003 * resp)))
    for n, k in (("Spine", 0.3), ("Spine1", 0.35), ("Spine2", 0.35)):
        girar(n, QX(-6.0 * olha_cima * k + 9.0 * abatido * k - 3.0 * cabeca_m * k) @ QY(-1.0 * k))
    girar("Neck", QX(-10.0 * olha_cima + 10.0 * abatido + PESC_FR * cabeca_m) @ QZ(2.0 * nao) @ QY(3.0 * cabeca_m))
    girar("Head", QX(-18.0 * olha_cima + 14.0 * abatido + CAB_FR * cabeca_m) @ QZ(5.0 * nao))
    for L, sx in LADOS:
        yz = YZ(L, -6.0); a0 = cab_rest(f"{L}Foot")
        y_ = a0.y + (0.10 * recua if L == "Right" else 0.0)                  # pé direito recua meio passo
        perna(L, Vector((0.115 * sx, y_, a0.z)) + yz @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")), 0.0, yz, pela_bola=True, chao_bola=0.045)
    for L, sx in LADOS:
        if cabeca_m > 0.001:
            braco(L, ABRE0, 2.0 + 4.0 * abatido, 12.0, ombro_sobe=1.5 - 3.0 * abatido)
            bpy.context.view_layer.update(); p0 = cab(f"{L}Hand"); hd0 = (cab(f"{L}Hand") - cab(f"{L}ForeArm")).normalized()
            S, nS = ponto_cabeca(sx)
            f = Vector((-sx, 0.0, FZ)); f = (f - nS * f.dot(nS)).normalized()            # dedos atrás da cabeça, apontando para o meio
            f = (f - nS * 0.18).normalized()                                               # acompanham a curva do crânio
            pulso_c = S + nS * 0.012 - f * 0.075                                           # centro da palma sobre S
            k = suave(cabeca_m)
            ctrl = Vector((sx * 0.30, -0.16, 1.26))                                        # sobe pela frente do peito (sem abrir em asa)
            pulso = p0 * (1 - k) ** 2 + ctrl * (2 * (1 - k) * k) + pulso_c * (k * k)
            hd = hd0.lerp(f, k).normalized()
            hc_ = cab("Head") + (cab("head_end") - cab("Head")) * 0.5
            pal = Vector((-sx, 0, 0)).lerp(-nS, suave((k - 0.35) / 0.6)).normalized()      # palma vira para a cabeça só perto dela
            polo = Vector((sx * 0.4, 0.3, -1.0)).normalized().lerp(Vector((sx, POLO_Y, POLO_Z)).normalized(), suave(k * 1.3 - 0.2))                                               # cotovelos para os lados, um pouco abaixo
            gap = 9.0
            for _ in range(8):                                                             # encosta sem entrar na cabeça
                braco_sem_torcao(L, pulso, polo, f, pal, ombro_sobe=1.5 + OMBRO * k, mao_k=suave((k - 0.55) / 0.45))
                pen, nr = penetracao(MAOS[L], CABECA); gap = -pen
                alvo_gap = 0.004 if k >= 0.999 else max(0.004, 0.08 * (1 - k))
                if k >= 0.999:
                    if abs(gap - alvo_gap) < 0.0015: break
                elif gap >= alvo_gap: break
                pulso = pulso + nS * (alvo_gap - gap)
            FOLGA[L] = min(FOLGA.get(L, 9), gap)
            if k >= 0.999: FOLGA_MAX[L] = max(FOLGA_MAX.get(L, 0), gap)
        else:
            braco(L, ABRE0, 2.0 + 4.0 * abatido, 10.0 + 3 * resp, ombro_sobe=1.5 - 3.0 * abatido, ombro_frente=-3.0 * abatido)
    bpy.context.view_layer.update()


N0X, N0Y, N0Z = globals().get('N0', (0.55, 0.75, 0.30)); FZ = globals().get('FZ', 0.25)
POLO_Y, POLO_Z = globals().get('POLO', (-0.10, 0.08)); OMBRO = globals().get('OMBRO', 8.0); CAB_FR = globals().get('CAB_FR', 2.0); PESC_FR = globals().get('PESC_FR', 3.0)
MAOS = {"Left": None, "Right": None}; CABECA = None; FOLGA = {}; FOLGA_MAX = {}


def ponto_cabeca(sx):
    """ponto da superfície da cabeça em cima-ao-lado (direção n0 a partir do centro do crânio) e a normal dele"""
    bpy.context.view_layer.update()
    co, no = malha_atual()
    hc = cab("Head") + (cab("head_end") - cab("Head")) * 0.55
    hm = (mw @ PB["Head"].matrix).to_3x3().normalized() @ rest_w("Head").to_3x3().normalized().inverted()   # segue a cabeça
    n0 = hm @ Vector((sx * N0X, N0Y, N0Z)).normalized()
    v = co[CABECA] - np.array(hc); dist = np.linalg.norm(v, axis=1); cosang = (v @ np.array(n0)) / np.maximum(dist, 1e-6)
    cand = np.nonzero(cosang > np.cos(math.radians(9)))[0]
    k = cand[np.argmax(dist[cand])] if len(cand) else np.argmax(cosang)
    i = CABECA[k]; return Vector(co[i]), Vector(no[i]).normalized()


def fd_mao(L, mao, k):
    bpy.context.view_layer.update()
    fd = (cab(f"{L}Hand") - cab(f"{L}ForeArm")).normalized()
    return fd.lerp(mao, k).normalized()


MAOS["Left"] = L_._verts(["LeftHand"], 2); MAOS["Right"] = L_._verts(["RightHand"], 2); CABECA = L_._verts(["Head"], 2)

import numpy as np
import foto_lib; importlib.reload(foto_lib)
me = M.data; nv = len(me.vertices)
ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
g = L_._grupos(); dom = g["dom"]
zera(); bpy.context.view_layer.update(); c0, _ = malha_atual()
reg = np.isin(dom, ["LeftArm", "RightArm", "LeftShoulder", "RightShoulder", "Spine2"]) & (c0[:, 2] > 1.0)
sel = reg[ed[:, 0]] & reg[ed[:, 1]]
L0 = np.linalg.norm(c0[ed[sel, 0]] - c0[ed[sel, 1]], axis=1); ok = L0 > 1e-5
QT = globals().get("QT", 40)
pose(QT); bpy.context.view_layer.update(); c1, _ = malha_atual()
r = np.linalg.norm(c1[ed[sel, 0]] - c1[ed[sel, 1]], axis=1)[ok] / L0[ok]; d = np.abs(np.log(r))
print(f"MANGA/ombro: esticamento p99 {100*(np.exp(np.percentile(d, 99))-1):.0f}%  p99.9 {100*(np.exp(np.percentile(d, 99.9))-1):.0f}%  max {100*(np.exp(d.max())-1):.0f}%")
print("desvio da dobra (graus):", {k: round(v) for k, v in DESC.items()})
print("giro do braço (graus):", {k: round(v) for k, v in GIRO_B.items()}, "antebraço:", {k: round(v) for k, v in ANG_ANT.items()})
print("desvio", {k: round(v) for k, v in DESC.items()}, "giro braço", {k: round(v) for k, v in GIRO_B.items()}, "antebraço pedido", {k: round(v) for k, v in PED.items()}, "usado", {k: round(v) for k, v in ANG_ANT.items()})
pen = {L: -penetracao(MAOS[L], CABECA)[0] for L, _ in LADOS}; print("folga mão-cabeça cm", {k: round(100*v, 2) for k, v in pen.items()})
for L, _s in LADOS: print(L, "pulso", tuple(round(c, 3) for c in cab(f"{L}Hand")), "cotovelo", tuple(round(c, 3) for c in cab(f"{L}ForeArm")))
h = cab("Head"); P = globals().get("PREF_T", "60")
for v, yaw, pit in (("frente", 0, 5), ("lado", -90, 5), ("tras", 180, 20), ("diag", -35, 10)):
    foto_lib.render(f"{P}_{v}", (h.x, h.y, h.z + 0.0), 0.95, yaw, pit, res=(600, 600))
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]
P = globals().get("PREF_O", "76o")
for L in ("Left", "Right"):
    a = R.matrix_world @ R.pose.bones[f"{L}Arm"].head; sx = 1 if L == "Left" else -1
    for v, yaw, pit in (("frente", 0, 5), ("lado", 90 * sx, 5), ("tras", 180, 5), ("baixo", 40 * sx, -35)):
        foto_lib.render(f"{P}_{L}_{v}", (a.x, a.y, a.z), 0.5, yaw, pit, res=(500, 500))
