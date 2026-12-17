"""Pipa do peito do Otávio no tamanho/posição da ficha (10/12/2026, v2).

Apaga a pipa anterior (caixa (640,760)-(885,905), centro ~(730,835)) e redesenha com
pipa_peito.py: ALTURA 160 px, meia-largura 0,78·H (o UV do peito esquerdo estreita a
horizontal), desloc_y -30 (o -y da textura vai para o peito ESQUERDO), desloc_x -10.
Uso: python pipa_peito_v2.py textura_sem_pipa_nova.png saida.png
"""
import sys
from PIL import Image, ImageDraw
import pipa_peito as pp

if __name__ == "__main__":
    ent, sai = sys.argv[1], sys.argv[2]
    im = Image.open(ent).convert("RGBA")
    ImageDraw.Draw(im).rectangle((640, 760, 885, 905), fill=pp.AZUL)
    im.save(sai)
    pp.APAGAR = (0, 0, 0, 0)
    pp.ALTURA = 160
    pp.LARG = 0.78
    pp.main(sai, sai, -30, -10)
