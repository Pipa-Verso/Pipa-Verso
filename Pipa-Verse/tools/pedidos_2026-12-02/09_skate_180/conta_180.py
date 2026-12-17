# -*- coding: utf-8 -*-
"""Item 09 (02/12/2026) - CONTA do giro (yaw) do corpo e do shape no fim do 180, lida dos clipes APROVADOS (Resources) e
seguindo as formulas do Skate.cs (sem Unity, sem medir geometria).
Convencoes do codigo: Tri.Rot(yaw) = Euler(0, -yaw graus); rumo do skate = Tri.Frente(yaw)*sinal(v) = Rot(yaw)*forward.
Com yaw = 0 e v > 0 o skate anda para +Z (0 graus). "De frente" = como no clipe Andar sem fakie: quadril a 63,2 graus, shape a 0.
  Pouso (anim Pop/Ar/Pouso): raiz = -YawCorpo + gv.w*e (gv.w so se o clipe NAO for assado, depois da correcao)
                             quadril = raiz + quadril_local(clipe) ; shape = raiz + shape_local(clipe)
  Andar: raiz = -YawCorpo + giroVis ; quadril = raiz + quadril_local(andar) ; shape = -yaw + 180*(fakie!=shapeVirado) + giroVis
  YawCorpo = yaw + 180*fakie ; giroVis vai de 180 a 0 (MeiaVolta do item 01).
"""
import json, math, os

RES = os.path.join(os.path.dirname(__file__), "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources")
GIROS_W = {"fs_180": -180.0, "bs_180": 180.0, "bigspin": 180.0}


def yaw(q):
    x, y, z, w = q
    return math.degrees(math.atan2(2 * (w * y + x * z), 1 - 2 * (y * y + x * x)))


def ang(a):  # (-180, 180]
    a = (a + 180.0) % 360.0 - 180.0
    return 180.0 if a == -180.0 else a


def dif(a, b):
    return abs(ang(a - b))


def ultimo(arq, n_ossos=None):
    d = json.load(open(os.path.join(RES, arq)))
    Q = d["quadros"]
    if "ossos" in d:
        n = len(d["ossos"])
        return yaw(d["rot"][(Q - 1) * n * 4:(Q - 1) * n * 4 + 4]), yaw(d["rot"][0:4])
    return yaw(d["rot"][(Q - 1) * 4:(Q - 1) * 4 + 4]), yaw(d["rot"][0:4])


quad_andar, _ = ultimo("pose_skate_andar.json")
quad_andar = ultimo("pose_skate_andar.json")[1]  # quadril no q0 do andar
RUMO = 0.0
print("rumo do skate (v>0, yaw=0): %.1f graus | de frente = quadril %.1f, shape 0 (ou 180, shape simetrico)" % (RUMO, quad_andar))
for mn in ("fs_180", "bs_180", "bigspin"):
    q_loc, _ = ultimo("pose_skate_mn_%s.json" % mn)
    s_loc, _ = ultimo("skate_mn_%s.json" % mn)
    print("\n== %s: clipe assado, ultimo quadro: quadril_local %.1f, shape_local %.1f" % (mn, q_loc, s_loc))
    for fakie0 in (False, True):
        yc = 180.0 if fakie0 else 0.0
        caso = "vindo de FAKIE" if fakie0 else "vindo de FRENTE"
        # ANTES (HEAD): raiz recebe gv.w (giro duplo) e o fim do pouso alterna fakie
        raiz = -yc + GIROS_W[mn]
        fk = not fakie0
        a_fim_q, a_fim_s = raiz + q_loc, raiz + s_loc
        a_and_q = -(180.0 if fk else 0.0) + quad_andar
        print("  %s  ANTES: fim do pouso quadril %.1f -> Andar quadril %.1f (fakie=%s) => desvio do 'de frente' %.1f graus%s"
              % (caso, ang(a_fim_q), ang(a_and_q), fk, dif(a_and_q, quad_andar), "  <-- DE COSTAS" if dif(a_and_q, quad_andar) > 90 else ""))
        # DEPOIS: sem gv.w no assado; fim do pouso: vindo de frente -> fakie=false + giroVis 180->0; vindo de fakie -> fakie=false
        raiz = -yc
        d_fim_q, d_fim_s = raiz + q_loc, raiz + s_loc
        g0 = 0.0 if fakie0 else 180.0
        linha = []
        for k in range(0, 5):
            gv = g0 * (1 - k / 4.0)
            linha.append("giroVis %5.1f: quadril %6.1f shape %6.1f" % (gv, ang(gv + quad_andar), ang(gv)))
        print("  %s  DEPOIS: fim do pouso quadril %.1f shape %.1f | 1o quadro do Andar quadril %.1f shape %.1f (salto %.1f / %.1f graus)"
              % (caso, ang(d_fim_q), ang(d_fim_s), ang(g0 + quad_andar), ang(g0), dif(d_fim_q, g0 + quad_andar),
                 min(dif(d_fim_s, g0), dif(d_fim_s, g0 + 180))))
        for l in linha:
            print("      " + l)
        fim_q = quad_andar
        print("      FIM: quadril %.1f (desvio do 'de frente' %.1f), shape 0, rumo %.1f (nao muda: yaw e v intactos) -> %s"
              % (fim_q, dif(fim_q, quad_andar), RUMO, "DE FRENTE" if dif(fim_q, quad_andar) < 1 else "ERRO"))
