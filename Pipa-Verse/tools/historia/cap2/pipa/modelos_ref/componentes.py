# 28/10/2026: acha cada pipa nas imagens de referência (fundo branco) e lista as caixas, para traçar uma por uma.
import numpy as np, sys
from PIL import Image
from scipy import ndimage as nd
for f in ("r1.jpg","r2.jpg","r3.png","r4.jpg","r5.jpg","r6.webp"):
    im = Image.open("refs/"+f).convert("RGB"); a = np.asarray(im).astype(np.float32)/255
    mx, mn = a.max(2), a.min(2)
    fundo = (mn > 0.86) & (mx - mn < 0.08)
    obj = ~fundo
    obj = nd.binary_closing(obj, iterations=3)
    lab, n = nd.label(obj)
    sl = nd.find_objects(lab)
    caixas = [(s[1].start, s[0].start, s[1].stop, s[0].stop, int((lab[s]==i+1).sum())) for i, s in enumerate(sl)]
    caixas = [c for c in caixas if c[4] > 400]
    print(f, im.size, len(caixas))
    for c in sorted(caixas, key=lambda c:(c[1]//150, c[0])): print("  ", c)
