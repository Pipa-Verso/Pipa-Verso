# Cabeça em 4 vistas na MESMA escala: cada foto é escalada pela altura do corpo inteiro (topo da cabeça até a sola),
# a mesma pessoa nas 4 fotos; recorte = topo até 24 % da altura (pega o pescoço e a gola), centrado no centro da cabeça.
import numpy as np, matplotlib.colors as mc, os
from PIL import Image
from scipy import ndimage
F = r"D:/Pipa Verse/Pipa-Verse/Npcs/DIgo 2/"; O = r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy/saida/cabeca4/"
os.makedirs(O, exist_ok=True)
ALT_CORPO = 3200; FR = 0.235; L = 1024
for vista, arq in [('front', 'Frente.jpg'), ('back', 'Costas.jpg'), ('left', 'Esquerda.jpg'), ('right', 'Direita.jpg')]:
    a = np.array(Image.open(F + arq).convert('RGB')); H = mc.rgb_to_hsv(a / 255.0)
    fundo = (H[..., 0] > 0.55) & (H[..., 0] < 0.66) & (H[..., 1] > 0.5)
    m = ~fundo; lab, n = ndimage.label(m); s = ndimage.sum(m, lab, range(1, n + 1)); m = ndimage.binary_fill_holes(lab == (np.argmax(s) + 1))
    ys, xs = np.nonzero(m); y0, y1 = ys.min(), ys.max(); alt = y1 - y0
    yc = int(y0 + FR * alt); mh = m.copy(); mh[yc:] = False
    W = a.shape[1]; xs_h = np.nonzero(mh[: int(y0 + 0.17 * alt)].any(0))[0]
    # só a cabeça: componente que contém o topo, sem os braços (na T-pose os braços estão abaixo do corte)
    cxh = (xs_h.min() + xs_h.max()) / 2
    k = ALT_CORPO / alt
    rgba = np.dstack([a, (mh * 255).astype(np.uint8)])
    im = Image.fromarray(rgba).resize((round(W * k), round(a.shape[0] * k)), Image.LANCZOS)
    top = y0 * k; cxk = cxh * k; lado = FR * ALT_CORPO * 1.12
    box = (int(cxk - lado / 2), int(top - lado * 0.05), int(cxk + lado / 2), int(top + lado * 0.95))
    c = im.crop(box).resize((L, L), Image.LANCZOS); c.save(O + vista + '.png')
    print(vista, 'altura corpo px', alt, 'escala', round(k, 3))
