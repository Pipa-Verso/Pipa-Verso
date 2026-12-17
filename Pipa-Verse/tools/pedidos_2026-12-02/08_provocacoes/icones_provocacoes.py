"""
02/12/2026 (item 08): ícones das 8 provocações da roda a pé (Resources/Manobras/ape_prov_<id>.png), no mesmo estilo dos ícones das
manobras (tools/manobras/icones_manobras.py: silhueta branca em fundo transparente, 128x128, desenho em 512 px e reduzido).
Boneco de frente em pé, com o gesto de cada provocação.
Uso: python -I tools/pedidos_2026-12-02/08_provocacoes/icones_provocacoes.py <pasta Resources/Manobras>
"""
import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "manobras"))
from icones_manobras import Tela, salvar, VAZIO, BRANCO  # noqa: E402

CAB, R_CAB = (256, 112), 46
OMBRO, QUADRIL = (256, 178), (256, 300)
OE, OD = (214, 184), (298, 184)          # ombros esquerdo/direito (na tela)
QE, QD = (232, 300), (280, 300)


def corpo(t, pernas="retas", cabeca_dx=0, cabeca_dy=0, tronco_dx=0):
    """Cabeça, tronco e pernas; os braços ficam por conta de cada ícone."""
    t.disco((CAB[0] + cabeca_dx, CAB[1] + cabeca_dy), R_CAB)
    t.linha([(OMBRO[0] + tronco_dx, OMBRO[1]), QUADRIL], w=34)
    t.linha([OE, OD], w=26)
    if pernas == "retas":
        t.linha([QE, (226, 380), (220, 450)])
        t.linha([QD, (286, 380), (292, 450)])
    elif pernas == "passo":
        t.linha([QE, (210, 372), (190, 440)])
        t.linha([QD, (300, 360), (282, 410), (318, 440)])
    elif pernas == "samba":
        t.linha([QE, (214, 376), (226, 446)])
        t.linha([QD, (306, 368), (300, 420), (330, 430)])
    elif pernas == "abertas":
        t.linha([QE, (206, 380), (190, 450)])
        t.linha([QD, (306, 380), (322, 450)])


def olhos_vazios(t, dx=0, dy=0, boca=None, lingua=False):
    """Recortes transparentes no rosto (olhos, boca)."""
    cx, cy = CAB[0] + dx, CAB[1] + dy
    for ox in (-16, 16):
        t.d.ellipse((cx + ox - 6, cy - 12, cx + ox + 6, cy), fill=VAZIO)
    if boca == "riso":
        t.d.chord((cx - 22, cy, cx + 22, cy + 32), 0, 180, fill=VAZIO)
    elif boca == "aberta":
        t.d.ellipse((cx - 12, cy + 10, cx + 12, cy + 30), fill=VAZIO)
    if lingua:
        t.d.ellipse((cx - 14, cy + 22, cx + 14, cy + 62), fill=BRANCO)
        t.d.line([(cx, cy + 30), (cx, cy + 52)], fill=VAZIO, width=4)


def nota(t, x, y, s=1.0):
    """Nota musical (dancinhas)."""
    t.d.ellipse((x - 18 * s, y - 12 * s, x + 18 * s, y + 12 * s), fill=BRANCO)
    t.d.line([(x + 15 * s, y), (x + 15 * s, y - 70 * s)], fill=BRANCO, width=int(9 * s))
    t.d.line([(x + 15 * s, y - 70 * s), (x + 45 * s, y - 52 * s)], fill=BRANCO, width=int(9 * s))


def icone(id_):
    t = Tela()
    if id_ == "prov_lingua":
        corpo(t)
        # polegares nas têmporas, dedos abertos para cima (orelhas de burro)
        for lado in (-1, 1):
            o = OE if lado < 0 else OD
            tem = (CAB[0] + lado * 52, CAB[1] - 6)
            t.linha([o, (CAB[0] + lado * 110, 160), tem], w=22)
            for k in range(3):
                a = math.radians(-90 + lado * (20 + 22 * k))
                t.linha([tem, (tem[0] + 62 * math.cos(a) + lado * 10, tem[1] + 62 * math.sin(a))], w=12)
        olhos_vazios(t, boca="aberta", lingua=True)
    elif id_ == "prov_passinho":
        corpo(t, pernas="passo", tronco_dx=8)
        t.linha([OE, (180, 236), (196, 290)])
        t.linha([OD, (338, 226), (356, 270)])
        olhos_vazios(t, boca="riso")
        nota(t, 400, 120, 0.9)
        nota(t, 110, 90, 0.7)
    elif id_ == "prov_vem":
        corpo(t)
        t.linha([OE, (196, 250), (214, 296)])
        t.linha([OD, (350, 200), (420, 186)])           # braço estendido, palma para cima
        for k in range(2):
            t.linha([(420, 186), (446 + 6 * k, 156 - 18 * k)], w=12)
        for r in (40, 62):
            t.d.arc((430 - r, 150 - r, 430 + r, 150 + r), 200, 260, fill=BRANCO, width=10)
        olhos_vazios(t)
    elif id_ == "prov_rir_apontando":
        corpo(t, cabeca_dx=-10, cabeca_dy=6)
        t.linha([OD, (360, 176), (440, 168)], w=24)     # apontando
        t.linha([OE, (196, 250), (248, 262)])           # mão na barriga
        olhos_vazios(t, dx=-10, dy=6, boca="riso")
        for dx, dy in ((-96, -40), (-110, 6)):
            t.d.line([(CAB[0] + dx, CAB[1] + dy), (CAB[0] + dx - 34, CAB[1] + dy - 10)], fill=BRANCO, width=10)
    elif id_ == "prov_bater_peito":
        corpo(t, pernas="abertas")
        t.linha([OE, (206, 240), (246, 214)])           # mão no peito
        t.linha([OD, (360, 150), (392, 96)])            # braço aberto para cima
        for a in (-150, -120, -90):
            r = math.radians(a)
            t.d.line([(250 + 46 * math.cos(r), 214 + 46 * math.sin(r)), (250 + 76 * math.cos(r), 214 + 76 * math.sin(r))], fill=BRANCO, width=10)
        olhos_vazios(t)
    elif id_ == "prov_nem_ai":
        corpo(t, cabeca_dx=10)
        t.linha([(OE[0], OE[1] - 14), (150, 200), (122, 166)])   # ombros subindo, mãos abertas para cima
        t.linha([(OD[0], OD[1] - 14), (362, 200), (390, 166)])
        for x in (122, 390):
            t.d.line([(x - 18, 160), (x + 18, 160)], fill=BRANCO, width=12)
        olhos_vazios(t, dx=10)
    elif id_ == "prov_sambinha":
        corpo(t, pernas="samba", tronco_dx=-8)
        t.linha([OE, (164, 168), (130, 120)])
        t.linha([OD, (332, 240), (372, 214)])
        olhos_vazios(t, boca="riso")
        nota(t, 404, 120, 0.8)
    elif id_ == "prov_cade":
        corpo(t)
        t.linha([OD, (330, 120), (CAB[0] + 6, CAB[1] - 52)], w=22)   # mão em pala na testa
        t.linha([(CAB[0] - 30, CAB[1] - 56), (CAB[0] + 40, CAB[1] - 56)], w=14)
        t.linha([OE, (196, 250), (214, 296)])
        olhos_vazios(t)
        t.d.arc((370, 60, 450, 140), 180, 360, fill=BRANCO, width=12)   # "?"
        t.d.line([(450, 100), (412, 140), (412, 166)], fill=BRANCO, width=12)
        t.disco((412, 196), 9)
    else:
        raise ValueError(id_)
    return t.im


IDS = ["prov_lingua", "prov_passinho", "prov_vem", "prov_rir_apontando", "prov_bater_peito", "prov_nem_ai", "prov_sambinha", "prov_cade"]

if __name__ == "__main__":
    pasta = sys.argv[1]
    for i in IDS:
        salvar(icone(i), os.path.join(pasta, f"ape_{i}.png"))
    print(f"{len(IDS)} ícones em {pasta}")
