"""Pipa do peito da camiseta do Otávio igual à ficha (10/12/2026).

Losango creme inclinado, mais alto que largo, com a vareta vertical e a travessa
cruzadas (as duas aparecem como um X por causa da inclinação), riscadas no azul da
camiseta, e a rabiola em zigue-zague embaixo. Apaga a pipa antiga e desenha a nova
deslocada para o peito esquerdo.

Uso: python pipa_peito.py textura.png saida.png [desloc_y] [desloc_x]
No UV da camiseta o eixo +x da textura é "para baixo" no corpo e o eixo y é a
horizontal do corpo; desloc_y move a pipa de lado, desloc_x sobe/desce.
"""
import math
import sys
from PIL import Image, ImageDraw

S = 8  # supersample
CREME = (236, 224, 190, 255)
AZUL = (37, 56, 155, 255)
APAGAR = (650, 690, 965, 815)  # caixa da pipa antiga + rabiola
CENTRO = (735, 753)  # centro antigo (x = vertical do corpo, y = horizontal)
ALTURA = 120  # px de textura, do bico de cima ao de baixo
INCLINA = math.radians(-18)
LARG = 0.48  # meia-largura do losango / ALTURA (v2 usa 0,78: o UV do peito esquerdo estreita mais)


def corpo_para_tex(u, v, cx, cy):
    """u = horizontal do corpo, v = para baixo no corpo -> (x, y) da textura."""
    ru = u * math.cos(INCLINA) - v * math.sin(INCLINA)
    rv = u * math.sin(INCLINA) + v * math.cos(INCLINA)
    return (cx + rv, cy + ru)


def main(entrada, saida, dy=0.0, dx=0.0):
    im = Image.open(entrada).convert("RGBA")
    d0 = ImageDraw.Draw(im)
    d0.rectangle(APAGAR, fill=AZUL)

    cx, cy = CENTRO[0] + dx, CENTRO[1] + dy
    x0, y0 = int(cx - 110), int(cy - 160)
    x1, y1 = int(cx + 170), int(cy + 160)
    caixa = im.crop((x0, y0, x1, y1))
    w, h = caixa.size
    g = caixa.resize((w * S, h * S), Image.NEAREST)
    d = ImageDraw.Draw(g)

    def p(u, v):
        x, y = corpo_para_tex(u, v, cx, cy)
        return ((x - x0) * S, (y - y0) * S)

    H = ALTURA
    topo, baixo = (0, -0.55 * H), (0, 0.45 * H)
    trav_v = -0.18 * H
    # 0,48: o UV do peito estreita a horizontal; na malha fica ~0,7 da altura, como na ficha
    esq, dir_ = (-LARG * H, trav_v), (LARG * H, trav_v)
    d.polygon([p(*topo), p(*dir_), p(*baixo), p(*esq)], fill=CREME)
    risco = int(3.2 * S)
    d.line([p(*topo), p(*baixo)], fill=AZUL, width=risco)
    d.line([p(*esq), p(*dir_)], fill=AZUL, width=risco)
    # rabiola em zigue-zague
    pts, v = [], baixo[1]
    for i in range(9):
        u = (8 if i % 2 else -8) * (0.4 if i == 0 else 1)
        pts.append(p(u, v + 4 + i * 9))
    d.line(pts, fill=CREME, width=int(4 * S), joint="curve")
    im.paste(g.resize((w, h), Image.LANCZOS), (x0, y0))
    im.save(saida)


if __name__ == "__main__":
    a = sys.argv
    main(a[1], a[2], float(a[3]) if len(a) > 3 else 0.0, float(a[4]) if len(a) > 4 else 0.0)
