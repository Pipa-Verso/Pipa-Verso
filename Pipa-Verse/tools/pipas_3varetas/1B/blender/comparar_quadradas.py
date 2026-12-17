# 11/11/2026 (1B): foto da referência | foto do modelo, lado a lado, para as 16 quadradas
from PIL import Image, ImageDraw
import numpy as np
M = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/"
ns = {}; exec(open(M + 'caixas.py', encoding='utf-8').read(), ns)
tab = [v for v in ns.values() if isinstance(v, dict) and 'r6.webp' in v][0]
F = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/fotos/quadradas/"
def recorte(p):
    im = Image.open(p).convert('RGB'); a = np.asarray(im).astype(int); m = np.abs(a - a[2, 2]).sum(2) > 14
    ys, xs = np.nonzero(m); return im.crop((xs.min() - 10, ys.min() - 10, xs.max() + 10, ys.max() + 10))
for grupo, arq, cols in (('seda', ['r2.jpg', 'r3.png'], 2), ('plastico', ['r6.webp'], 3)):
    linhas = []; H = 260
    for f in arq:
        for n, x0, y0, x1, y1 in tab[f]:
            ref = Image.open(M + 'refs/' + f).convert('RGB').crop((x0, max(0, y0 - 15), x1, y1))
            mod = recorte(F + n + '.png')
            ref = ref.resize((int(ref.width * H / ref.height), H)); mod = mod.resize((int(mod.width * H / mod.height), H))
            im = Image.new('RGB', (ref.width + mod.width + 30, H + 22), 'white'); im.paste(ref, (0, 22)); im.paste(mod, (ref.width + 30, 22))
            ImageDraw.Draw(im).text((4, 4), n + '  (foto | modelo)', fill=(200, 0, 0)); linhas.append(im)
    W = max(i.width for i in linhas); rows = (len(linhas) + cols - 1) // cols
    out = Image.new('RGB', (W * cols, (H + 22) * rows), 'white')
    for k, i in enumerate(linhas): out.paste(i, ((k % cols) * W, (k // cols) * (H + 22)))
    out.save(F + f'comparar_{grupo}.png')
