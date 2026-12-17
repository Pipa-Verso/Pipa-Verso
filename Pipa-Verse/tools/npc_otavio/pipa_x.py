"""Redesenha a pipa do peito da camiseta do Otávio igual à ficha: losango creme,
contorno fino escuro e um X ligando os meios dos lados (antes era um "+").

Uso: python pipa_x.py textura.png saida.png
Os vértices do losango estão em pixels da textura 2048 (UV girado: a rabiola sai
para a direita na textura = para baixo no corpo).
"""
import sys
from PIL import Image, ImageDraw

S = 8  # supersample
CREME = (236, 226, 196, 255)
ESCURO = (25, 37, 92, 255)
AZUL = (37, 56, 155, 255)
ESQ, TOPO, DIR, BAIXO = (668, 753), (714, 707), (795, 753), (714, 800)


def main(entrada, saida):
    im = Image.open(entrada).convert("RGBA")
    x0, y0, x1, y1 = 655, 695, 805, 812  # caixa só do losango (rabiola fica)
    caixa = im.crop((x0, y0, x1, y1))
    w, h = caixa.size
    grande = caixa.resize((w * S, h * S), Image.NEAREST)
    d = ImageDraw.Draw(grande)

    def p(pt):
        return ((pt[0] - x0) * S, (pt[1] - y0) * S)

    losango = [p(ESQ), p(TOPO), p(DIR), p(BAIXO)]
    # apaga a borda clara antiga (1-2 px fora do losango) com o azul do fundo
    folga = 3 * S
    largo = [(ESQ[0] - 3, ESQ[1]), (TOPO[0], TOPO[1] - 3), (DIR[0] + 3, DIR[1]), (BAIXO[0], BAIXO[1] + 3)]
    d.polygon([p(q) for q in largo], fill=AZUL)
    d.polygon(losango, fill=CREME)
    meio = lambda a, b: ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    m_et, m_td = meio(ESQ, TOPO), meio(TOPO, DIR)
    m_db, m_be = meio(DIR, BAIXO), meio(BAIXO, ESQ)
    larg = int(1.6 * S)
    d.line([p(m_et), p(m_db)], fill=ESCURO, width=larg)
    d.line([p(m_td), p(m_be)], fill=ESCURO, width=larg)
    d.line(losango + [losango[0]], fill=ESCURO, width=int(1.2 * S), joint="curve")
    pequeno = grande.resize((w, h), Image.LANCZOS)
    im.paste(pequeno, (x0, y0))
    im.save(saida)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
