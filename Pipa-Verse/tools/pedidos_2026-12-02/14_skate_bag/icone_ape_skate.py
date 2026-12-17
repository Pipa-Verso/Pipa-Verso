"""
02/12/2026 (item 14): ícone da roda a pé para "equipar o skate" (Resources/Manobras/ape_skate.png), no mesmo estilo dos ícones das
manobras (tools/manobras/icones_manobras.py: silhueta branca em fundo transparente, 128x128): o shape de lado com as duas rodas.
Uso: python -I tools/pedidos_2026-12-02/14_skate_bag/icone_ape_skate.py <arquivo .png de saída>
"""
import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "manobras"))
from icones_manobras import Tela, salvar  # noqa: E402


def icone():
    t = Tela()
    cx, cy, meia = 256, 260, 170
    p0, p1 = (cx - meia, cy), (cx + meia, cy)
    nose = (p1[0] + 40 * math.cos(-0.6), p1[1] + 40 * math.sin(-0.6))
    tail = (p0[0] - 40 * math.cos(0.6), p0[1] - 40 * math.sin(0.6))
    t.linha([tail, p0, p1, nose], w=30)
    for k in (-0.62, 0.62):
        rx = cx + k * meia
        t.linha([(rx - 22, cy + 10), (rx, cy + 34), (rx + 22, cy + 10)], w=14)   # truck
        t.disco((rx, cy + 58), 30)                                               # roda
    return t.im


if __name__ == "__main__":
    salvar(icone(), sys.argv[1])
    print("ok", sys.argv[1])
