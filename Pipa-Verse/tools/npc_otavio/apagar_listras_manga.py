"""Apaga as listras creme da camiseta (pintadas em pedaços na UV), preservando a pipa do peito.
Uso: python apagar_listras_manga.py in.png out.png"""
import sys
import numpy as np
from PIL import Image, ImageFilter

AZUL = (37, 56, 155)
PIPA = (600, 700, 1000, 950)  # x0,y0,x1,y1 (px da textura 2048) — não mexer

im = Image.open(sys.argv[1]).convert('RGBA')
a = np.asarray(im).astype(int)
r, g, b = a[..., 0], a[..., 1], a[..., 2]
creme = (np.abs(r - AZUL[0]) + np.abs(g - AZUL[1]) + np.abs(b - AZUL[2])) > 6  # tudo que não é o azul de fundo
m = Image.fromarray((creme * 255).astype('uint8')).filter(ImageFilter.MaxFilter(5))
m = np.asarray(m) > 0
x0, y0, x1, y1 = PIPA
m[y0:y1, x0:x1] = False
a[m, 0], a[m, 1], a[m, 2] = AZUL
Image.fromarray(a.astype('uint8'), 'RGBA').save(sys.argv[2])
print('pixels apagados', int(m.sum()))
