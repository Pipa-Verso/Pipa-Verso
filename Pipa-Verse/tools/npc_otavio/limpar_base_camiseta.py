"""Limpa a textura base da camiseta do Otávio antes de desenhar as faixas.

Uso: python limpar_base_camiseta.py entrada.png saida.png
Tira restos creme/claros da base (deixam pontinhos no ombro): todo pixel que foge
mais de 18 do azul royal [37,56,155] vira azul liso; o resto fica com variação
limitada a ±10. A pipa do peito (região 690:820, 640:960) é preservada.
Depois: python faixas_manga.py camiseta.obj saida.png Camiseta_Q5_AlbedoTransparency.png
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

a = np.array(Image.open(sys.argv[1]).convert("RGBA")).astype(int)
rgb = a[..., :3]
blue = np.array([37, 56, 155])
d = rgb - blue
dev = np.abs(d).max(-1)
kite = np.zeros(dev.shape, bool)
kite[690:820, 640:960] = True
out = ndimage.binary_dilation(dev > 18, iterations=2) & ~kite
rgb2 = blue + np.clip(d, -10, 10)
rgb2[out] = blue
rgb2[kite] = rgb[kite]
a[..., :3] = rgb2
Image.fromarray(a.clip(0, 255).astype(np.uint8)).save(sys.argv[2])
