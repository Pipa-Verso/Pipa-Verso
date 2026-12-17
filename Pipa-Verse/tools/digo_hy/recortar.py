# Recorta cada peça das fotos (Frente/Costas) em RGBA, só a peça (sem corpo, sem fundo), para o Hunyuan gerar a peça sozinha.
import numpy as np, colorsys
from PIL import Image
from scipy import ndimage
F = r"D:/Pipa Verse/Pipa-Verse/Npcs/DIgo 2/"; O = r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy/pecas/"
def hsv(a):
    import matplotlib.colors as mc; return mc.rgb_to_hsv(a[..., :3] / 255.0)
def salvar(a, m, nome):
    m = ndimage.binary_opening(m, iterations=2); lab, n = ndimage.label(m)
    if n: s = ndimage.sum(m, lab, range(1, n + 1)); m = np.isin(lab, [i + 1 for i, v in enumerate(s) if v > 0.02 * s.max()])
    m = ndimage.binary_fill_holes(m)
    ys, xs = np.nonzero(m); y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
    rgba = np.dstack([a[..., :3], (m * 255).astype(np.uint8)])[y0:y1 + 1, x0:x1 + 1]
    h, w = rgba.shape[:2]; L = int(max(h, w) * 1.15); c = np.zeros((L, L, 4), np.uint8); c[..., :3] = 255
    oy, ox = (L - h) // 2, (L - w) // 2; c[oy:oy + h, ox:ox + w] = rgba
    Image.fromarray(c).save(O + nome + ".png"); print(nome, w, h)
for vista, arq in [('front', 'Frente.jpg'), ('back', 'Costas.jpg')]:
    a = np.array(Image.open(F + arq).convert('RGB')).astype(np.int32); H = hsv(a.astype(np.float32))
    fundo = (H[..., 0] > 0.53) & (H[..., 0] < 0.66) & (H[..., 1] > 0.45)
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    verm = ((H[..., 0] < 0.03) | (H[..., 0] > 0.95)) & (H[..., 1] > 0.55) & (H[..., 2] > 0.25)
    # camiseta: vermelho acima da bermuda
    yb = 672 if vista == 'front' else 690
    salvar(a, verm & (yy < yb) & (yy > 230), 'camiseta_' + vista)
    # bermuda: tudo que não é fundo entre a barra da camiseta e o joelho, sem pele
    verm_cam = verm & (H[..., 2] > 0.55) & (yy < yb + 30)
    pele = (H[..., 0] > 0.03) & (H[..., 0] < 0.11) & (H[..., 1] > 0.25) & (H[..., 1] < 0.85) & (H[..., 2] > 0.35)
    yk = 905 if vista == 'front' else 920
    salvar(a, ~fundo & ~pele & (yy >= yb + 14) & (yy < yk) & ~verm_cam, 'bermuda_' + vista)
    # tênis (com meia): pés, do cano da meia para baixo, cada lado
    branco = (H[..., 1] < 0.15) & (H[..., 2] > 0.75)
    for lado, (xa, xb) in [('dir', (380, 627)), ('esq', (627, 880))]:
        fundo_t = fundo & ~((H[..., 0] > 0.50) & (H[..., 0] < 0.56) & (H[..., 2] > 0.85))
        salvar(a, ~fundo_t & ~pele & (yy > 990) & (yy < 1215) & (xx >= xa) & (xx < xb), f'tenis_{lado}_' + vista)
