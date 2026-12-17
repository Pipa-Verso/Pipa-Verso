"""
Ícones das manobras (17/10/2026, pedido do Eduardo: botões redondos em cima do minimapa, como no print do Rider's Republic).
Silhueta branca em fundo transparente, 128x128, uma por manobra: ciclista na BMX, skatista no shape e pipa com rabiola,
com a pose/seta de cada manobra. Desenho em 512 px e reduzido (antisserrilhado).

Uso:  python -I tools/manobras/icones_manobras.py <pasta Resources/Manobras>
"""
import math
import os
import sys

from PIL import Image, ImageDraw

N = 512
LARG = 26          # espessura dos membros e do quadro
BRANCO = (255, 255, 255, 255)
VAZIO = (0, 0, 0, 0)


class Tela:
    """Desenho com transformação (giro em volta de um pivô + deslocamento) e cortes transparentes."""

    def __init__(self):
        self.im = Image.new("RGBA", (N, N), VAZIO)
        self.d = ImageDraw.Draw(self.im)
        self.ang = 0.0
        self.piv = (256, 256)
        self.mov = (0, 0)

    def p(self, x, y):
        a = math.radians(self.ang)
        px, py = self.piv
        dx, dy = x - px, y - py
        return (px + dx * math.cos(a) - dy * math.sin(a) + self.mov[0],
                py + dx * math.sin(a) + dy * math.cos(a) + self.mov[1])

    def linha(self, pts, w=LARG, cor=BRANCO):
        q = [self.p(*t) for t in pts]
        self.d.line(q, fill=cor, width=w)
        for x, y in q:
            self.d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=cor)

    def disco(self, c, r, cor=BRANCO):
        x, y = self.p(*c)
        self.d.ellipse((x - r, y - r, x + r, y + r), fill=cor)

    def anel(self, c, r, w):
        x, y = self.p(*c)
        self.d.ellipse((x - r, y - r, x + r, y + r), outline=BRANCO, width=w)

    def poligono(self, pts, cor=BRANCO):
        self.d.polygon([self.p(*t) for t in pts], fill=cor)


# ------------------------------------------------------------------ setas (sem transformação: ficam no lugar do ícone)
def seta_arco(t, c, r, a0, a1, w=16, ponta=True):
    """Arco de a0 a a1 (graus, sentido horário na tela) com ponta no fim."""
    n = 40
    pts = [(c[0] + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
            c[1] + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
    t.d.line(pts, fill=BRANCO, width=w, joint="curve")
    x, y = pts[0]
    t.d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=BRANCO)
    if ponta:
        ponta_em(t, pts[-2], pts[-1], w)


def seta_linha(t, pts, w=16):
    t.d.line(pts, fill=BRANCO, width=w, joint="curve")
    x, y = pts[0]
    t.d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=BRANCO)
    ponta_em(t, pts[-2], pts[-1], w)


def ponta_em(t, a, b, w):
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    L = w * 2.6
    esq = (b[0] - L * math.cos(ang - 0.5), b[1] - L * math.sin(ang - 0.5))
    dir_ = (b[0] - L * math.cos(ang + 0.5), b[1] - L * math.sin(ang + 0.5))
    fim = (b[0] + w * 0.6 * math.cos(ang), b[1] + w * 0.6 * math.sin(ang))
    t.d.polygon([fim, esq, dir_], fill=BRANCO)


def curva(pts_ctrl, n=48):
    """Bezier cúbica."""
    (x0, y0), (x1, y1), (x2, y2), (x3, y3) = pts_ctrl
    out = []
    for i in range(n + 1):
        s = i / n
        u = 1 - s
        out.append((u ** 3 * x0 + 3 * u * u * s * x1 + 3 * u * s * s * x2 + s ** 3 * x3,
                    u ** 3 * y0 + 3 * u * u * s * y1 + 3 * u * s * s * y2 + s ** 3 * y3))
    return out


def chao(t, y=440, x0=70, x1=442):
    t.d.line([(x0, y), (x1, y)], fill=BRANCO, width=12)


def brilhos(t, c):
    for ang in (-60, -20, 20):
        a = math.radians(ang - 90)
        x0, y0 = c[0] + 40 * math.cos(a), c[1] + 40 * math.sin(a)
        x1, y1 = c[0] + 70 * math.cos(a), c[1] + 70 * math.sin(a)
        t.d.line([(x0, y0), (x1, y1)], fill=BRANCO, width=12)


# ------------------------------------------------------------------ BMX
RODA_T, RODA_F, RODA_R = (150, 360), (362, 360), 64


def bmx(t, perna="pedal", braco="guidao", tronco="normal", sem_bike=False):
    """Ciclista na BMX, de perfil, indo para a direita."""
    if not sem_bike:
        for c in (RODA_T, RODA_F):
            t.anel(c, RODA_R, 18)
            t.disco(c, 10)
        mov = (250, 360)
        t.linha([RODA_T, mov, (318, 262), (196, 270), RODA_T])
        t.linha([RODA_F, (322, 236)])
        t.linha([(322, 236), (306, 214), (346, 208)], w=20)
        t.linha([(196, 270), (190, 244)], w=20)
        t.linha([(168, 240), (214, 240)], w=18)    # selim
    # corpo
    if tronco == "normal":
        cabeca, ombro, quadril = (318, 104), (296, 150), (214, 214)
    elif tronco == "em_pe":
        cabeca, ombro, quadril = (300, 92), (284, 140), (236, 214)
    else:  # superman: deitado para trás
        cabeca, ombro, quadril = (300, 150), (262, 170), (150, 196)
    t.disco(cabeca, 34)
    t.linha([ombro, quadril], w=34)
    # braços
    if braco == "guidao":
        t.linha([ombro, (322, 190), (330, 214)])
    elif braco == "um":
        t.linha([ombro, (322, 190), (330, 214)])
        t.linha([ombro, (250, 96), (214, 66)])          # outra mão no ar
    elif braco == "banco":
        t.linha([ombro, (322, 190), (330, 214)])
        t.linha([ombro, (236, 230), (200, 246)])        # mão no banco
    elif braco == "x":
        t.linha([ombro, (340, 186), (306, 214)])
        t.linha([ombro, (298, 196), (346, 208)])
    # pernas
    if perna == "pedal":
        t.linha([quadril, (276, 286), (250, 352)])
    elif perna == "um":
        t.linha([quadril, (276, 286), (250, 352)])
        t.linha([quadril, (130, 262), (80, 300)])       # um pé estendido para trás
    elif perna == "sem":
        t.linha([quadril, (150, 160), (96, 150)])
        t.linha([quadril, (300, 160), (360, 150)])
    elif perna == "cancan":
        t.linha([quadril, (276, 286), (250, 352)])
        t.linha([quadril, (300, 250), (380, 262)])
    elif perna == "pegs":
        t.linha([quadril, (226, 300), (178, 360)])      # pé no peg traseiro
    elif perna == "superman":
        t.linha([quadril, (90, 200), (40, 210)])


def icone_bike(id_):
    t = Tela()
    # (rotação do conjunto, pivô, deslocamento, pose, seta)
    pivo_t, pivo_f = (RODA_T[0], RODA_T[1] + RODA_R), (RODA_F[0], RODA_F[1] + RODA_R)
    ar = (0, -70)
    poses = {
        "wheelie": (-24, pivo_t, (30, 0), {}, None),
        "manual": (-20, pivo_t, (30, 0), {"perna": "pegs"}, None),
        "fakie": (0, pivo_t, (0, 0), {}, "tras"),
        "track_stand": (0, pivo_t, (0, 0), {"tronco": "em_pe"}, "equilibrio"),
        "endo": (22, pivo_f, (-30, 0), {"tronco": "em_pe"}, None),
        "peg_wheelie": (-24, pivo_t, (30, 0), {"perna": "pegs"}, None),
        "hop_180": (0, pivo_t, ar, {}, "a180"),
        "half_cab": (0, pivo_t, ar, {}, "a180_tras"),
        "one_hander": (-6, pivo_t, ar, {"braco": "um"}, None),
        "one_footer": (-6, pivo_t, ar, {"perna": "um"}, None),
        "hop_360": (0, pivo_t, ar, {}, "a360"),
        "hop_barspin": (-6, pivo_t, ar, {}, "guidao"),
        "nose_manual": (20, pivo_f, (-30, 0), {"tronco": "em_pe"}, None),
        "no_footer": (-6, pivo_t, ar, {"perna": "sem"}, None),
        "seat_grab": (-6, pivo_t, ar, {"braco": "banco"}, None),
        "tabletop": (-30, (256, 300), ar, {}, None),
        "double_barspin": (-6, pivo_t, ar, {}, "guidao2"),
        "truckdriver": (0, pivo_t, ar, {}, "a360_guidao"),
        "backflip": (-150, (256, 280), (0, -10), {}, "flip"),
        "superman_seat_grab": (-6, pivo_t, ar, {"tronco": "superman", "perna": "superman", "braco": "banco"}, None),
        "hang_five": (22, pivo_f, (-30, 0), {"tronco": "em_pe", "perna": "um"}, None),
        "hitchhiker": (26, pivo_f, (-30, 0), {"tronco": "em_pe", "perna": "pegs"}, None),
    }
    ang, piv, mov, pose, seta = poses[id_]
    t.ang, t.piv, t.mov = ang, piv, mov
    bmx(t, **pose)
    t.ang, t.mov = 0, (0, 0)
    no_ar = mov[1] < 0
    if no_ar and seta != "flip":
        chao(t, 486)
    setas(t, seta, (256, 250))
    return t.im


def setas(t, seta, c):
    if seta is None:
        return
    if seta == "tras":
        seta_linha(t, [(400, 470), (110, 470)])
    elif seta == "equilibrio":
        seta_arco(t, (256, 120), 120, 200, 245, ponta=True)
        seta_arco(t, (256, 120), 120, 340, 295, ponta=True)
    elif seta == "a180":
        seta_arco(t, (c[0], 60), 180, 20, 160)
    elif seta == "a180_tras":
        seta_linha(t, [(420, 500), (300, 500)])
        seta_arco(t, (c[0], 60), 180, 20, 160)
    elif seta == "a360":
        seta_arco(t, c, 236, -60, 250)
    elif seta == "guidao":
        seta_arco(t, (330, 200), 60, 200, 520)
    elif seta == "guidao2":
        seta_arco(t, (330, 200), 52, 200, 520)
        seta_arco(t, (330, 200), 84, 200, 520)
    elif seta == "quadro":
        seta_arco(t, (256, 320), 200, 160, 380)
    elif seta == "a360_guidao":
        seta_arco(t, c, 236, -60, 250)
        seta_arco(t, (330, 200), 52, 200, 520, w=12)
    elif seta == "a360_quadro":
        seta_arco(t, c, 236, -60, 250)
        seta_arco(t, (256, 320), 150, 160, 360, w=12)
    elif seta == "flip":
        seta_arco(t, (256, 260), 236, 0, -300)
    elif seta == "decade":
        seta_arco(t, (300, 150), 110, 110, 430)


# ------------------------------------------------------------------ skate
def skatista(t, shape_ang=0, shape_dy=0, shape_curto=False, corpo="base", cabeca_dx=0, sem_shape=False, invertido=False):
    """Skatista de lado (base regular) em cima do shape."""
    if not sem_shape:
        cx, cy = 256, 380 + shape_dy
        a = math.radians(shape_ang)
        meia = 70 if shape_curto else 150
        p0 = (cx - meia * math.cos(a), cy - meia * math.sin(a))
        p1 = (cx + meia * math.cos(a), cy + meia * math.sin(a))
        nose = (p1[0] + 30 * math.cos(a - 0.6), p1[1] + 30 * math.sin(a - 0.6))
        tail = (p0[0] - 30 * math.cos(a + 0.6), p0[1] - 30 * math.sin(a + 0.6))
        t.linha([tail, p0, p1, nose], w=22)
        if not invertido:
            for k in (-0.62, 0.62):
                rx, ry = cx + k * meia * math.cos(a), cy + k * meia * math.sin(a)
                ox, oy = 34 * -math.sin(a), 34 * math.cos(a)
                t.disco((rx + ox, ry + oy), 22)
        else:
            for k in (-0.62, 0.62):
                rx, ry = cx + k * meia * math.cos(a), cy + k * meia * math.sin(a)
                ox, oy = -34 * -math.sin(a), -34 * math.cos(a)
                t.disco((rx + ox, ry + oy), 22)
    pe_t, pe_f = (186, 352 + shape_dy * 0.6), (326, 352 + shape_dy * 0.6)
    if corpo == "base":
        quadril, ombro, cabeca = (258, 240), (262, 150), (270 + cabeca_dx, 100)
        joelho_t, joelho_f = (214, 296), (306, 296)
        t.linha([ombro, (200, 196), (150, 210)])
        t.linha([ombro, (324, 194), (376, 196)])
    else:  # agachado (grind/manual)
        quadril, ombro, cabeca = (252, 266), (276, 190), (296 + cabeca_dx, 142)
        joelho_t, joelho_f = (200, 300), (316, 286)
        t.linha([ombro, (210, 220), (156, 224)])
        t.linha([ombro, (340, 214), (392, 210)])
    t.disco(cabeca, 34)
    t.linha([ombro, quadril], w=34)
    t.linha([quadril, joelho_t, pe_t])
    t.linha([quadril, joelho_f, pe_f])


def icone_skate(id_):
    t = Tela()
    corrimao = lambda: (t.d.line([(60, 470), (452, 470)], fill=BRANCO, width=14),
                        t.d.line([(120, 470), (120, 510)], fill=BRANCO, width=12),
                        t.d.line([(392, 470), (392, 510)], fill=BRANCO, width=12))
    ar = -60
    defs = {
        "manual": dict(rot=-14, piv=(110, 420), pose=dict(corpo="agachado")),
        "nose_manual": dict(rot=14, piv=(402, 420), pose=dict(corpo="agachado")),
        "fakie": dict(pose={}, seta="tras"),
        "nollie": dict(rot=14, piv=(256, 420), mov=(0, ar), chao=True),
        "pop_shove_it": dict(mov=(0, ar), pose=dict(shape_curto=True, shape_dy=40), seta="giro_shape", chao=True),
        "fs_180": dict(mov=(0, ar), seta="a180", chao=True),
        "bs_180": dict(mov=(0, ar), seta="a180_inv", chao=True),
        "kickflip": dict(mov=(0, ar), pose=dict(shape_ang=-30, shape_dy=50), seta="flip", chao=True),
        "heelflip": dict(mov=(0, ar), pose=dict(shape_ang=30, shape_dy=50), seta="flip_inv", chao=True),
        "grind_50_50": dict(pose=dict(corpo="agachado"), seta="corrimao", trilho=True),
        "boardslide": dict(pose=dict(corpo="agachado", shape_curto=True), seta="corrimao", trilho=True),
        "shove_360": dict(mov=(0, ar), pose=dict(shape_curto=True, shape_dy=40), seta="giro_shape2", chao=True),
        "varial_kickflip": dict(mov=(0, ar), pose=dict(shape_ang=-30, shape_dy=50, shape_curto=True), seta="flip_giro", chao=True),
        "varial_heelflip": dict(mov=(0, ar), pose=dict(shape_ang=30, shape_dy=50, shape_curto=True), seta="flip_giro", chao=True),
        "hardflip": dict(mov=(0, ar), pose=dict(shape_ang=-70, shape_dy=40, shape_curto=True), seta="flip", chao=True),
        "inward_heelflip": dict(mov=(0, ar), pose=dict(shape_ang=40, shape_dy=50, shape_curto=True), seta="flip_giro", chao=True),
        "bigspin": dict(mov=(0, ar), pose=dict(shape_curto=True, shape_dy=40), seta="giro_corpo", chao=True),
        "grind_5_0": dict(rot=-12, piv=(110, 420), pose=dict(corpo="agachado"), seta="corrimao", trilho=True),
        "nosegrind": dict(rot=12, piv=(402, 420), pose=dict(corpo="agachado"), seta="corrimao", trilho=True),
        "lipslide": dict(pose=dict(corpo="agachado", shape_curto=True), seta="corrimao_inv", trilho=True),
        "tailslide": dict(rot=-8, piv=(110, 420), pose=dict(corpo="agachado"), seta="corrimao", trilho=True),
        "tre_flip": dict(mov=(0, ar), pose=dict(shape_ang=-35, shape_dy=50, shape_curto=True), seta="tre", chao=True),
        "laser_flip": dict(mov=(0, ar), pose=dict(shape_ang=35, shape_dy=50, shape_curto=True), seta="tre", chao=True),
        "impossible": dict(mov=(0, ar), pose=dict(shape_ang=-80, shape_dy=30, shape_curto=True), seta="impossible", chao=True),
        "double_kickflip": dict(mov=(0, ar), pose=dict(shape_ang=-30, shape_dy=50), seta="flip2", chao=True),
        "casper": dict(rot=-20, piv=(110, 420), pose=dict(corpo="agachado", invertido=True)),
        "darkslide": dict(pose=dict(corpo="agachado", invertido=True), seta="corrimao", trilho=True),
        "smith": dict(rot=10, piv=(256, 420), pose=dict(corpo="agachado"), seta="corrimao", trilho=True),
        "feeble": dict(rot=-16, piv=(256, 420), pose=dict(corpo="agachado"), seta="corrimao", trilho=True),
        "crooked": dict(rot=16, piv=(402, 420), pose=dict(corpo="agachado"), seta="corrimao", trilho=True),
        "kickflip_boardslide": dict(pose=dict(corpo="agachado", shape_curto=True, shape_ang=-20), seta="flip_corrimao", trilho=True),
    }
    d = defs[id_]
    t.ang, t.piv, t.mov = d.get("rot", 0), d.get("piv", (256, 420)), d.get("mov", (0, 0))
    skatista(t, **d.get("pose", {}))
    t.ang, t.mov = 0, (0, 0)
    if d.get("chao"):
        chao(t, 486)
    if d.get("trilho"):
        corrimao()
    s = d.get("seta")
    if s == "tras":
        seta_linha(t, [(400, 486), (110, 486)])
    elif s == "a180":
        seta_arco(t, (256, 60), 180, 20, 160)
    elif s == "a180_inv":
        seta_arco(t, (256, 60), 180, 160, 20)
    elif s in ("giro_shape", "giro_shape2"):
        seta_arco(t, (256, 330), 110, 20, 160 if s == "giro_shape" else 330, w=14)
    elif s == "giro_corpo":
        seta_arco(t, (256, 330), 110, 20, 330, w=14)
        seta_arco(t, (256, 60), 180, 20, 160)
    elif s in ("flip", "flip_inv"):
        seta_arco(t, (256, 330), 120, 200 if s == "flip" else 340, 340 if s == "flip" else 200, w=14)
    elif s == "flip2":
        seta_arco(t, (256, 330), 100, 200, 340, w=12)
        seta_arco(t, (256, 330), 136, 200, 340, w=12)
    elif s == "flip_giro":
        seta_arco(t, (256, 330), 120, 200, 340, w=12)
        seta_arco(t, (256, 330), 150, 30, 150, w=12)
    elif s == "tre":
        seta_arco(t, (256, 330), 110, 200, 340, w=12)
        seta_arco(t, (256, 330), 150, 20, 330, w=12)
    elif s == "impossible":
        seta_arco(t, (206, 360), 90, -90, 250, w=12)
    elif s in ("corrimao", "corrimao_inv"):
        a, b = (110, 120), (330, 120)
        seta_linha(t, [a, b] if s == "corrimao" else [b, a], w=14)
    elif s == "flip_corrimao":
        seta_arco(t, (256, 330), 120, 200, 340, w=12)
        seta_linha(t, [(110, 110), (330, 110)], w=14)
    return t.im


# ------------------------------------------------------------------ pipa
def pipa(t, c=(256, 200), esc=1.0, ang=0, rabiola=True):
    """Pipa (quadrado de seda na diagonal) com varetas recortadas e rabiola com laços."""
    t.ang, t.piv = ang, c
    cx, cy = c
    h, w = 120 * esc, 96 * esc
    topo, dir_, base, esq = (cx, cy - h), (cx + w, cy - h * 0.15), (cx, cy + h), (cx - w, cy - h * 0.15)
    t.poligono([topo, dir_, base, esq])
    t.linha([topo, base], w=int(9 * esc), cor=VAZIO)
    t.linha([esq, dir_], w=int(9 * esc), cor=VAZIO)
    if rabiola:
        pts = curva([base, (cx - 60 * esc, cy + h + 70 * esc), (cx + 70 * esc, cy + h + 110 * esc), (cx - 10 * esc, cy + h + 190 * esc)], 24)
        t.linha(pts, w=int(10 * esc))
        for i in (6, 12, 18, 24):
            x, y = pts[i]
            t.linha([(x - 18 * esc, y - 6 * esc), (x + 18 * esc, y + 6 * esc)], w=int(14 * esc))
    t.ang = 0


def icone_pipa(id_):
    t = Tela()
    if id_ == "desbicar":
        pipa(t, (200, 170), 0.8, 150)
        seta_linha(t, [(300, 120), (360, 210), (300, 290), (360, 380), (310, 460)])
    elif id_ == "retao":
        pipa(t, (256, 170), 0.8, 180)
        seta_linha(t, [(256, 300), (256, 490)], w=20)
    elif id_ == "tenteio":
        pipa(t, (256, 200), 0.8, 0)
        seta_arco(t, (256, 120), 200, 140, 110, w=16)
        seta_arco(t, (256, 120), 200, 40, 70, w=16)
    elif id_ == "manda_linha":
        pipa(t, (300, 190), 0.75, 40)
        seta_arco(t, (300, 190), 140, -40, 230, w=14)
        seta_linha(t, [(90, 470), (200, 330)], w=12)
    elif id_ == "dar_tapa":
        pipa(t, (256, 270), 0.8, 0)
        seta_linha(t, [(120, 300), (120, 60)], w=18)
        seta_linha(t, [(392, 300), (392, 60)], w=18)
    elif id_ == "bracada":
        pipa(t, (330, 140), 0.65, -20)
        seta_linha(t, [(300, 300), (110, 470)], w=20)
        seta_linha(t, [(380, 330), (220, 480)], w=12)
    elif id_ == "cabecada":
        pipa(t, (256, 130), 0.6, 0, rabiola=False)
        seta_arco(t, (256, 300), 160, -70, 250, w=18)
    elif id_ == "finta":
        pipa(t, (256, 150), 0.7, 0)
        seta_linha(t, [(60, 460), (190, 380), (120, 300), (300, 250), (452, 330)], w=16)
    elif id_ == "rasante":
        pipa(t, (110, 120), 0.55, 140)
        seta_linha(t, curva([(150, 200), (200, 470), (330, 470), (452, 200)]), w=16)
        chao(t, 500)
    elif id_ == "piao":
        pipa(t, (256, 220), 0.75, 45, rabiola=False)
        seta_arco(t, (256, 220), 170, -90, 200, w=16)
        seta_arco(t, (256, 220), 210, 90, 380, w=12)
    elif id_ == "arrastar":
        pipa(t, (110, 140), 0.6, 120)
        seta_linha(t, [(170, 220), (470, 420)], w=20)
        t.d.line([(300, 470), (500, 360)], fill=BRANCO, width=8)
    elif id_ == "oito":
        pipa(t, (256, 70), 0.42, 0, rabiola=False)
        pts = [(256 + 150 * math.sin(s), 300 + 120 * math.sin(2 * s)) for s in [i / 60 * 2 * math.pi for i in range(58)]]
        seta_linha(t, pts, w=16)
    elif id_ == "cabecada_dupla":
        pipa(t, (256, 100), 0.5, 0, rabiola=False)
        seta_arco(t, (256, 300), 170, -70, 250, w=14)
        seta_arco(t, (256, 300), 110, -70, 250, w=14)
    elif id_ == "queda_de_bico":
        pipa(t, (256, 110), 0.65, 180)
        seta_linha(t, curva([(256, 220), (256, 470), (300, 470), (440, 160)]), w=18)
        chao(t, 500)
    return t.im


BIKE = ["wheelie", "manual", "fakie", "track_stand", "endo", "peg_wheelie", "hop_180", "half_cab", "one_hander", "one_footer",
        "x_up", "hop_360", "hop_barspin", "nose_manual", "footjam", "footjam_tailwhip", "toboggan", "no_footer", "seat_grab", "can_can",
        "tabletop", "hop_tailwhip", "double_barspin", "truckdriver", "tailwhip_360", "backflip", "superman_seat_grab", "hang_five",
        "hitchhiker", "whiplash", "decade"]
SKATE = ["manual", "nose_manual", "fakie", "nollie", "pop_shove_it", "fs_180", "bs_180", "kickflip", "heelflip", "grind_50_50",
         "boardslide", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip", "bigspin", "grind_5_0",
         "nosegrind", "lipslide", "tailslide", "tre_flip", "laser_flip", "impossible", "double_kickflip", "casper", "darkslide",
         "smith", "feeble", "crooked", "kickflip_boardslide"]
PIPA = ["desbicar", "retao", "tenteio", "manda_linha", "dar_tapa", "bracada", "cabecada", "finta", "rasante", "piao", "arrastar",
        "oito", "cabecada_dupla", "queda_de_bico"]


def salvar(im, caminho):
    # margem: o desenho ocupa o miolo do círculo do HUD
    caixa = im.getbbox()
    if caixa:
        im = im.crop(caixa)
    lado = max(im.size) * 1.08
    base = Image.new("RGBA", (int(lado), int(lado)), VAZIO)
    base.alpha_composite(im, ((int(lado) - im.size[0]) // 2, (int(lado) - im.size[1]) // 2))
    base.resize((128, 128), Image.LANCZOS).save(caminho)


def main():
    pasta = sys.argv[1]
    os.makedirs(pasta, exist_ok=True)
    for i in BIKE:
        salvar(icone_bike(i), os.path.join(pasta, f"bike_{i}.png"))
    for i in SKATE:
        salvar(icone_skate(i), os.path.join(pasta, f"skate_{i}.png"))
    for i in PIPA:
        salvar(icone_pipa(i), os.path.join(pasta, f"pipa_{i}.png"))
    print(f"{len(BIKE) + len(SKATE) + len(PIPA)} ícones em {pasta}")


if __name__ == "__main__":
    main()
