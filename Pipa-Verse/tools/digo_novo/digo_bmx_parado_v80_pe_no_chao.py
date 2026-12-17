# PARADO NA BMX — Digo novo (11/10). O jogador fica em pé por cima do tubo com os dois pés no chão
# (bike_anim/parado_bmx_APROVADA_fonte.py); o Digo não cabe (gancho 0,40 m, tubo 0,47 m na BMX dele de 80%), então, como
# combinado com o Eduardo: continua SENTADO, a bike inclina 27° para a esquerda e o pé esquerdo apoia no chão na ponta
# (30°, lei do tornozelo); pé direito no pedal da frente; mãos fechadas nas manoplas (mesma pegada do pedalar); tronco e
# cabeça endireitam (em pé no mundo); laço de 2 s com respiração leve. No jogo a BMX do Digo inclina INCLINA graus no parado.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
import digo_bmx_base as B; importlib.reload(B)
from digo_bmx_base import *
import bmx_pecas as BP; importlib.reload(BP)

NOME = globals().get("NOME", "digo_parado_bmx"); CICLO = 60
INCLINA = globals().get("INCLINA", 26.0); TH = globals().get("TH_P", -1.2)        # pedivela: pedal direito na frente, alto
H = 0.76; Y_Q = 0.11
B.QB = Quaternion((0, 1, 0), math.radians(INCLINA))
QB = B.QB
LADO_T = globals().get("LADO_T", (0.0, -0.15, -0.3))
POLO_E = globals().get("POLO_E", (0.8, 0.0, 0.3))
FRENTE_T = globals().get("FRENTE_T", (50.0, 64.0, 74.0))
PE_E = Vector(globals().get("PE_E", (0.44, -0.02, 0.047))); PONTA_E = globals().get("PONTA_E", 30.0)
preparar()
for t in R.animation_data.nla_tracks: t.mute = True
PEG = {}
for L, _s in LADOS:
    cur, u, npal, V, centro = pegada_contorno(L, R_MANOPLA); PEG[L] = (cur, u, npal, centro)
INFO = {}; ROLO = {}


def pose(q):
    zera()
    t = q / CICLO; resp = math.sin(2 * math.pi * t)
    lado = QY(INCLINA * 0.55)                                            # a pelve vai com o selim em parte
    girar("Hips", lado @ QX(30.0), QB @ Vector((0, Y_Q, H)) - cab_rest("Hips") + Vector((0, 0, 0.002 * resp)))
    girar("Spine", QY(INCLINA * LADO_T[0]) @ QX(FRENTE_T[0]))                        # mesma inclinação para a frente do pedalar (manoplas baixas)
    girar("Spine1", QY(INCLINA * LADO_T[1]) @ QX(FRENTE_T[1] - 1.0 * resp))
    girar("Spine2", QY(INCLINA * LADO_T[2]) @ QX(FRENTE_T[2] - 1.5 * resp))           # o peito endireita de lado (bike deitada 27°)
    girar("Neck", QX(FRENTE_T[2] * 0.45))
    girar("Head", QX(-4.0) @ QZ(-4.0))                                    # olha adiante, um pouco para a esquerda (onde vai descer)
    # pé esquerdo no chão, na ponta
    qf = Quaternion(LV, math.radians(PONTA_E)); tornozelo = PE_E - qf @ B.PE0["Left"] if B.PE0 else None
    B._pe0(); tornozelo = PE_E - qf @ B.PE0["Left"]
    f_e = B.ik_polo("Left", tornozelo, Vector((0.35, -1.0, 0.2)).normalized()); girar("LeftFoot", qf); girar("LeftToeBase", Quaternion())
    # pé direito no pedal da frente
    f_d, tg, phi = pe_no_pedal("Right", TH, Vector((-0.18, -1.0, 0.25)).normalized(), phi0=10.0, amp=0.0, ergue=0.047 + PEDAL_TOPO - 0.025 - 0.0025)
    INFO[q] = (f_e, f_d)
    bpy.context.view_layer.update()
    for L, sx in LADOS:
        cur, u, npal, centro = PEG[L]
        palma_para = QB @ (-U * 0.94 + F * 0.34).normalized()
        polo = Vector(POLO_E).normalized() if L == "Left" else Vector((sx * 0.30, 0.0, -0.30)).normalized()
        eixo_w = QB @ (LV * sx)
        if L not in ROLO:                                                    # a mão gira em volta da manopla até o pulso ficar reto
            melhor = None
            polos = [Vector(p_).normalized() for p_ in ((sx * 0.8, 0.0, 0.3), (sx * 0.8, 0.0, -0.3), (sx * 0.6, 0.6, 0.0), (sx * 0.6, -0.6, 0.0), (sx * 0.3, 0.0, -0.8))]
            for po in polos:
                for gr in range(-40, 41, 10):
                    pp = Quaternion(eixo_w, math.radians(gr)) @ palma_para
                    e_, g_ = mao_no_eixo(L, centro, u, npal, QB @ MANOPLA[L], eixo_w, pp, po, iter=6)
                    if e_ < 0.002 and (melhor is None or g_ < melhor[0]): melhor = (g_, gr, po)
            ROLO[L] = (melhor[1], melhor[2]) if melhor else (0, polo)
            print(L, "mão girada %d° em volta da manopla, cotovelo %s (pulso %.0f°)" % (ROLO[L][0], tuple(round(x, 2) for x in ROLO[L][1]), melhor[0] if melhor else -1))
        polo = ROLO[L][1]
        pp = Quaternion(eixo_w, math.radians(ROLO[L][0])) @ palma_para
        err, giro = mao_no_eixo(L, centro, u, npal, QB @ MANOPLA[L], eixo_w, pp, polo, iter=8)
        for dd, ang in cur.items(): dobrar_dedos(L, {dd: ang})
        INFO[(q, L)] = (err, giro)
    bpy.context.view_layer.update()


if __name__ == "__fila__" and not globals().get("SO_DEFINIR"):
    gravar(NOME, pose, CICLO)
    lo, hi = lei_pe(CICLO); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei: até 18° p/ cima, 35° p/ baixo]")
    print("falta de alcance dos pés (mm):", round(1000 * max(max(v) for k, v in INFO.items() if isinstance(k, int)), 1),
          "| eixo da pegada fora da manopla (mm):", round(1000 * max(v[0] for k, v in INFO.items() if not isinstance(k, int)), 1),
          "| giro mão×antebraço:", round(max(v[1] for k, v in INFO.items() if not isinstance(k, int))),
          "| por mão:", {L: (round(1000 * max(v[0] for k, v in INFO.items() if not isinstance(k, int) and k[1] == L), 1), round(max(v[1] for k, v in INFO.items() if not isinstance(k, int) and k[1] == L))) for L in ("Left", "Right")})
    for t in R.animation_data.nla_tracks: t.mute = False
