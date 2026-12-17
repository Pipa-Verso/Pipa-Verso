# PEDALAR SENTADO NA BMX — Digo novo (11/10), portado do pedalar_sentado_bmx_APROVADA do JOGADOR
# (bike_anim/pedalar_sentado_bmx_APROVADA_fonte.py), mesmas regras:
# - ciclo 36 q = 1 volta do pedivela (θ=0 pedal esquerdo embaixo, o de cima vai para a frente); no jogo o quadro sai do ângulo;
# - sentado no selim, pelve e tronco inclinados para alcançar as manoplas, cabeça olhando adiante;
# - bola do pé no centro do pedal, ponta desce no empurrão, lei do tornozelo (≤18° p/ cima);
# - joelhos para a frente e um pouco para fora; mãos FECHADAS nas manoplas, palma para baixo; ombros ±2° com a pedalada.
# Diferença medida: as pernas do Digo são mais curtas → quadril a 0,78 m (jogador 0,847) e o SELIM DA BIKE DELE desce pelo
# tubo até encostar na bunda (no Unity, a BMX do Digo usa o mesmo deslocamento do selim).
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
import digo_bmx_base as B; importlib.reload(B)
from digo_bmx_base import *
import bmx_pecas as BP; importlib.reload(BP)
import numpy as np

NOME = globals().get("NOME", "digo_pedalar_sentado_bmx"); CICLO = 36
JOELHO_FORA = globals().get("JOELHO_FORA", 0.18)
H = globals().get("H", 0.76); Y_Q = globals().get("Y_Q", 0.11)          # BMX 80%: quadril 0,76, 11 cm atrás do pedivela (lei do tornozelo)
INCL = globals().get("INCL", (30.0, 50.0, 62.0))          # pelve, Spine1, Spine2 (graus p/ a frente, no mundo; jogador chega a ~72° no peito)
CUR_M = {"Thumb": (20, 25, 25), "Index": (45, 60, 35), "Middle": (50, 65, 40), "Ring": (55, 70, 40), "Pinky": (60, 72, 40)}
preparar()
for t in R.animation_data.nla_tracks: t.mute = True
PEG = {}
for L, _s in LADOS:                                                         # dedos contornando a manopla, conferidos na pele
    cur, u, npal, V, centro = pegada_contorno(L, R_MANOPLA)
    PEG[L] = (cur, u, npal, centro)
    print(L, "pegada", {k: tuple(round(x) for x in v) for k, v in cur.items()})
INFO = {}


def pose(q):
    zera()
    th = 2 * math.pi * q / CICLO
    girar("Hips", QX(INCL[0]), Vector((0, Y_Q, H)) - cab_rest("Hips"))
    girar("Spine", QX(INCL[0] + (INCL[1] - INCL[0]) * 0.5))
    girar("Spine1", QX(INCL[1]))
    girar("Spine2", QX(INCL[2]) @ QZ(2.0 * math.sin(th)))                 # ombros acompanham a pedalada
    girar("Neck", QX(INCL[2] * 0.40))
    girar("Head", QX(-6.0))                                                # olha adiante
    for L, sx in LADOS:
        falta, tg, phi = pe_no_pedal(L, th, Vector((JOELHO_FORA * sx, -1.0, 0.25)).normalized(), ergue=0.047 + PEDAL_TOPO - 0.025 - 0.0025)   # sola do tênis 47 mm abaixo do osso, 1 mm acima do pedal
        INFO[(q, L)] = (falta, tg)
    bpy.context.view_layer.update()
    for L, sx in LADOS:
        cur, u, npal, centro = PEG[L]
        palma_para = (-U * 0.94 + F * 0.34).normalized()                   # palma por cima da manopla, um pouco para a frente
        err, giro = mao_no_eixo(L, centro, u, npal, MANOPLA[L], LV * sx, palma_para, Vector((sx * 0.30, 0.0, -0.30)).normalized())
        for dd, ang in cur.items(): dobrar_dedos(L, {dd: ang})
        INFO[(q, L + "mao")] = (err, giro)
    bpy.context.view_layer.update()


if __name__ == "__fila__" and not globals().get("SO_DEFINIR"):
    gravar(NOME, pose, CICLO)
    lo, hi = lei_pe(CICLO); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei: até 18° p/ cima, 35° p/ baixo]")
    print("falta de alcance do pé (mm):", round(1000 * max(v[0] for k, v in INFO.items() if len(k) == 2 and k[1] in ("Left", "Right")), 1),
          "| eixo da pegada fora da manopla (mm):", round(1000 * max(v[0] for k, v in INFO.items() if k[1].endswith("mao")), 1),
          "| giro mão×antebraço (graus):", round(max(v[1] for k, v in INFO.items() if k[1].endswith("mao"))))
    for t in R.animation_data.nla_tracks: t.mute = False
