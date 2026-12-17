# MONTAR NA BMX — Digo novo (11/10), roteiro do montar_bmx_APROVADA do JOGADOR (bike_anim/montar_bmx_APROVADA_fonte.py):
# - 0: em pé ao lado esquerdo da bike, segurando as duas manoplas, tronco virado para a bike;
# - 0–12: puxa a bike para si (inclina até 40°) e dá um passinho para fora (o tubo vem na direção dele);
# - 12–24: peso no pé esquerdo; a perna direita sobe (joelho alto), passa por cima do tubo deitado e pousa do outro lado;
# - 24–40: senta no selim e endireita a bike até 26° (o parado do Digo), pé direito vai ao pedal da frente, pé esquerdo
#   anda até o lugar do parado (na ponta);
# - 40–45: igual ao quadro 0 do digo_parado_bmx (emenda). No jogo, descer = montar ao contrário.
# A BMX do Digo é a de 80% (gancho dele a 0,40 m): com a bike deitada 40° o tubo de cima fica a ~0,36 m e a perna passa.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
import digo_bmx_base as B; importlib.reload(B)
from digo_bmx_base import *
import bmx_pecas as BP; importlib.reload(BP)

NOME = globals().get("NOME", "digo_montar_bmx"); N = 46; FIM_Q = 40
TH = -1.2                                             # pedivela parado (o mesmo do parado): pedal direito na frente, alto


def ss(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def chaves(f, ks):
    if f <= ks[0][0]: return ks[0][1]
    for (fa, a), (fb, b) in zip(ks, ks[1:]):
        if f <= fb:
            u = ss((f - fa) / (fb - fa))
            return a + (b - a) * u if not isinstance(a, Vector) else a.lerp(b, u)
    return ks[-1][1]


def V(x, y, z): return Vector((x, y, z))


ALFA = [(0, 12.0), (12, 40.0), (24, 40.0), (40, 26.0)]
def alfa(f): return chaves(f, ALFA)
def QBf(f): return Quaternion((0, 1, 0), math.radians(alfa(f)))


preparar()
for t in R.animation_data.nla_tracks: t.mute = True
# ---- fim: quadro 0 do parado do Digo
R.animation_data.action = bpy.data.actions["digo_parado_bmx"]; sc.frame_set(1); bpy.context.view_layer.update()
FIM = {pb.name: pb.matrix_basis.copy() for pb in PB}
QUAD_FIM = cab("Hips").copy(); PE_FIM = {L: cab(f"{L}Foot").copy() for L, _ in LADOS}
QPE_FIM = {L: (mw @ PB[f"{L}Foot"].matrix).to_quaternion() @ rest_w(f"{L}Foot").to_quaternion().inverted() for L, _ in LADOS}
R.animation_data.action = None; zera(); bpy.context.view_layer.update()
H_TORN = cab_rest("LeftFoot").z                      # tornozelo acima do chão com o pé plano
B._pe0()
PEG = {}
for L, _s in LADOS:
    cur, u, npal, Vv, centro = pegada_contorno(L, R_MANOPLA); PEG[L] = (cur, u, npal, centro)

# ---- roteiro (origem da bike no chão; x + = esquerda do Digo, −y = frente)
QUAD_MUNDO = [(0, V(0.36, -0.06, 0.605)), (4, V(0.36, -0.06, 0.59)), (8, V(0.47, -0.055, 0.55)), (11, V(0.56, -0.05, 0.53)), (15, V(0.58, -0.04, 0.54)), (22, V(0.50, 0.00, 0.57))]   # agacha para alcançar a manopla baixa
def quadril(f):
    if f <= 22: return chaves(f, QUAD_MUNDO)
    fim = QUAD_FIM
    if f >= FIM_Q: return fim
    # 22→40: do quadril em pé para o selim (preso à bike que endireita)
    sela = QBf(f) @ V(0, 0.11, 0.76)
    return QUAD_MUNDO[-1][1].lerp(sela, ss((f - 22) / 10)) if f < 32 else sela.lerp(fim, ss((f - 32) / 8))
PE_E = [(0, V(0.42, -0.04, 0)), (5, V(0.42, -0.04, 0)), (11, V(0.66, -0.03, 0)), (30, V(0.66, -0.03, 0)), (38, V(PE_FIM["Left"].x, PE_FIM["Left"].y, 0))]
PE_D_CHAO = [(0, V(0.26, -0.06, 0)), (6, V(0.26, -0.06, 0)), (12, V(0.52, -0.05, 0))]
PE_D_AR = [V(0.52, -0.05, 0.0), V(0.58, -0.10, 0.22), V(0.46, -0.12, 0.46), V(0.22, -0.10, 0.44), V(0.04, -0.08, 0.30), V(-0.06, -0.06, 0.20)]
def curva_pts(pts, u):
    n = len(pts) - 1; x = u * n; i = min(int(x), n - 1); t = x - i
    p0 = pts[max(i - 1, 0)]; p1 = pts[i]; p2 = pts[i + 1]; p3 = pts[min(i + 2, n)]
    return 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t)
def passo(ks, f, sobe=0.04):
    p = chaves(f, ks)
    for (fa, a), (fb, b) in zip(ks, ks[1:]):
        if fa < f < fb and (b - a).length > 0.01: return p + U * (H_TORN + sobe * math.sin(math.pi * (f - fa) / (fb - fa)))
    return p + U * H_TORN

INFO = {}; ROLO = {}


def pose(f):
    zera()
    if f >= FIM_Q:
        for n, Mb in FIM.items(): PB[n].matrix_basis = Mb
        bpy.context.view_layer.update(); return
    a = alfa(f); QB = QBf(f); B.QB = QB
    w = ss((f - 18) / 22)                                               # postura de pedalar/parado chega aos poucos
    curva_ = math.sin(math.pi * min(1.0, max(0.0, (f - 4) / 32)))           # inclina mais quando a manopla está baixa (bike deitada)
    giro = -28.0 * (1 - ss(f / 8))                                      # começa virado para a bike, depois de frente
    girar("Hips", QZ(giro * 0.5) @ QY(a * 0.55 * w) @ QX(10.0 + 20.0 * w), quadril(f) - cab_rest("Hips"))
    girar("Spine", QZ(giro * 0.7) @ QY(a * 0.20 * w) @ QX(20.0 + 22.0 * w + 14.0 * curva_))
    girar("Spine1", QZ(giro * 0.85) @ QX(28.0 + 30.0 * w + 18.0 * curva_))
    girar("Spine2", QZ(giro) @ QY(-a * 0.15 * w) @ QX(34.0 + 36.0 * w + 20.0 * curva_))
    girar("Neck", QZ(-giro * 0.3) @ QX(14.0 + 18.0 * w))
    girar("Head", QZ(-giro * 0.4) @ QX(-6.0))
    # pé esquerdo: no chão (perna do andar aprovado: o calcanhar sobe se o tornozelo chegar no limite); termina na ponta
    yz = YZ("Left", -6.0); a0 = cab_rest("LeftFoot")
    pe = chaves(f, PE_E); bola = Vector((pe.x, pe.y, a0.z)) + yz @ (cab_rest("LeftToeBase") - cab_rest("LeftFoot"))
    for (fa, pa), (fb, pb_) in zip(PE_E, PE_E[1:]):
        if fa < f < fb and (pb_ - pa).length > 0.01: bola = bola + U * 0.04 * math.sin(math.pi * (f - fa) / (fb - fa))
    perna("Left", bola, 30.0 * ss((f - 32) / 8), yz, pela_bola=True, limite=-15.0, chao_bola=0.045)
    # pé direito: chão → por cima do tubo → pedal da frente
    if f <= 12:
        yz = YZ("Right", -6.0); a0 = cab_rest("RightFoot")
        pe = chaves(f, PE_D_CHAO); bola = Vector((pe.x, pe.y, a0.z)) + yz @ (cab_rest("RightToeBase") - cab_rest("RightFoot"))
        for (fa, pa), (fb, pb_) in zip(PE_D_CHAO, PE_D_CHAO[1:]):
            if fa < f < fb and (pb_ - pa).length > 0.01: bola = bola + U * 0.04 * math.sin(math.pi * (f - fa) / (fb - fa))
        perna("Right", bola, 0.0, yz, pela_bola=True, limite=-15.0, chao_bola=0.045)
    else:
        # no ar (perna_livre do andar aprovado: pé segue a canela, ponta um pouco para baixo) até pousar no pedal
        if f < 24:
            u = ss((f - 12) / 12); alvo_d = curva_pts(PE_D_AR, u) + U * H_TORN
            polo = Vector((0.1 + 0.3 * math.sin(math.pi * u), -1.0, 0.6)).normalized()          # joelho sobe à frente, por cima do tubo
        else:
            k = ss((f - 24) / 12)
            B.QB = QB; f_d, tg, phi = pe_no_pedal("Right", TH, Vector((-0.18, -1.0, 0.25)).normalized(), phi0=10.0, amp=0.0, ergue=0.047 + PEDAL_TOPO - 0.025 - 0.0025)
            alvo_pedal = cab("RightFoot").copy()
            if k >= 0.999:
                alvo_d = None
            else:
                alvo_d = (PE_D_AR[-1] + U * H_TORN).lerp(alvo_pedal, k); polo = Vector((-0.18, -1.0, 0.25)).normalized()
        if alvo_d is not None:
            B.ik_polo("Right", alvo_d, polo); bpy.context.view_layer.update()
            perna_livre("Right", alvo_d, 10.0, YZ("Right", -6.0), chao_min=-9.0)
    bpy.context.view_layer.update()
    # mãos fechadas nas manoplas (a bike inclina), pulso o mais reto possível (giro da mão em volta da manopla)
    for L, sx in LADOS:
        cur, u_, npal, centro = PEG[L]
        eixo_w = QB @ (LV * sx); palma_para = QB @ (-U * 0.94 + F * 0.34).normalized()
        melhor = None
        for po in (Vector((sx * 0.8, 0.0, 0.3)), Vector((sx * 0.7, 0.7, 0.0)), Vector((sx * 0.7, -0.7, 0.0)), Vector((sx * 0.3, 0.0, -0.9))):
            for gr in range(-40, 41, 20):
                pp = Quaternion(eixo_w, math.radians(gr)) @ palma_para
                e_, g_ = mao_no_eixo(L, centro, u_, npal, QB @ MANOPLA[L], eixo_w, pp, po.normalized(), iter=5)
                custo = g_ + 2000 * e_ + 0.3 * abs(gr - ROLO.get(L, (gr, None))[0])        # sem saltos entre quadros
                if melhor is None or custo < melhor[0]: melhor = (custo, gr, po.normalized(), e_, g_)
        ROLO[L] = (melhor[1], melhor[2])
        pp = Quaternion(eixo_w, math.radians(melhor[1])) @ palma_para
        e_, g_ = mao_no_eixo(L, centro, u_, npal, QB @ MANOPLA[L], eixo_w, pp, melhor[2], iter=8)
        for dd, ang in cur.items(): dobrar_dedos(L, {dd: ang})
        INFO[(f, L)] = (e_, g_)
    bpy.context.view_layer.update()


if __name__ == "__fila__" and not globals().get("SO_DEFINIR"):
    gravar(NOME, pose, N - 1, ciclo=False)
    lo, hi = lei_pe(N - 1); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei: até 18° p/ cima, 35° p/ baixo]")
    print("mão fora da manopla (mm) máx:", round(1000 * max(v[0] for v in INFO.values()), 1), "| pulso máx:", round(max(v[1] for v in INFO.values())),
          "| piores quadros:", sorted(((round(1000 * v[0], 1), k) for k, v in INFO.items()), reverse=True)[:4])
    for t in R.animation_data.nla_tracks: t.mute = False
