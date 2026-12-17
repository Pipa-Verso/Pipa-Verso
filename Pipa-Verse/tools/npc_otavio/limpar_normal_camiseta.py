"""Aplaina no normal map da camiseta os relevos da estampa antiga (linhas/círculos fortes),
mantendo a trama fraca do tecido e a gola (anel). Uso: python limpar_normal_camiseta.py in.png out.png [limiar]"""
import sys
import numpy as np
from PIL import Image, ImageFilter

src, dst = sys.argv[1], sys.argv[2]
LIMIAR = int(sys.argv[3]) if len(sys.argv) > 3 else 45
GOLA = (1150, 60, 1530, 440)  # caixa x0,y0,x1,y1 do anel da gola (preservado)

im = Image.open(src).convert('RGBA')
n = np.asarray(im).astype(int)
dev = np.abs(n[:, :, 0] - 128) + np.abs(n[:, :, 1] - 128)
mask = Image.fromarray(((dev > LIMIAR) * 255).astype('uint8')).filter(ImageFilter.MaxFilter(9))
m = np.asarray(mask.filter(ImageFilter.GaussianBlur(2))).astype(float) / 255.0
x0, y0, x1, y1 = GOLA
m[y0:y1, x0:x1] = 0
flat = np.array([128, 128, 255, 255], float)
out = n * (1 - m[..., None]) + flat * m[..., None]
Image.fromarray(np.clip(out, 0, 255).astype('uint8'), 'RGBA').save(dst)
print('pixels aplainados', int((m > 0.5).sum()))
