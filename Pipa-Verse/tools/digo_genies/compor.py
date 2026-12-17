# folha: Genies | referência | contorno da referência (vermelho) por cima do Genies
import sys, numpy as np
from PIL import Image, ImageFilter
pref, vistas = sys.argv[1], sys.argv[2:]
F = 'D:/Pipa Verse/Pipa-Verse/tools/digo_genies/fotos/'
linhas = []
for v in vistas:
    g = Image.open(F + f'{pref}_{v}_gen.png').convert('RGB'); r = Image.open(F + f'{pref}_{v}_ref.png').convert('RGB')
    a = np.asarray(r).astype(int); bg = a[5, 5]
    m = (np.abs(a - bg).sum(2) > 30).astype(np.uint8) * 255
    borda = np.asarray(Image.fromarray(m).filter(ImageFilter.FIND_EDGES)) > 0
    e2 = np.asarray(r.convert('L').filter(ImageFilter.FIND_EDGES)) > 60
    o = np.asarray(g).copy(); o[borda | e2] = [255, 30, 30]
    w, h = g.size; L = Image.new('RGB', (w * 3, h)); L.paste(g, (0, 0)); L.paste(r, (w, 0)); L.paste(Image.fromarray(o), (2 * w, 0))
    linhas.append(L.resize((w * 3 // 3, h // 3)))
T = Image.new('RGB', (linhas[0].width, sum(l.height for l in linhas))); y = 0
for l in linhas: T.paste(l, (0, y)); y += l.height
T.save(F + f'{pref}_folha.png'); print(F + f'{pref}_folha.png')
