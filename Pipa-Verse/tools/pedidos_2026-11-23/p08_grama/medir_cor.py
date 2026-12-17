"""P08 — cor média do chão nas fotos de prova (mesma janela de pixels em todas) e comparação antes × depois.
Uso: python medir_cor.py antes|depois"""
import sys, glob, os
from PIL import Image
EV = r'D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p08_grama/'
for f in sorted(glob.glob(EV + sys.argv[1] + '_*.png')):
    im = Image.open(f).convert('RGB'); w, h = im.size
    caixa = (int(w * .31), int(h * .61), int(w * .69), int(h * .78))   # faixa de chão abaixo do centro (sem HUD)
    cr = im.crop(caixa); r, g, b = cr.resize((1, 1), Image.BOX).getpixel((0, 0))
    px = list(cr.get_flattened_data()) if hasattr(cr, 'get_flattened_data') else list(cr.getdata()); frio = 100.0 * sum(1 for (pr, pg, pb) in px if pb >= pr) / len(px)   # % de pixels com azul >= vermelho (terra/capim nunca)
    quente = r - b   # terra/grama: vermelho bem acima do azul; chão lavado pela névoa: R ≈ B ou B > R
    print('%-40s chão RGB (%3d,%3d,%3d)  R-B %+4d  pixels frios %5.1f%%  %s' % (os.path.basename(f), r, g, b, quente, frio, 'LAVADO/AZULADO' if quente < 20 or frio > 25 else 'terra/grama (quente)'))

# comparação fraco × normal no mesmo ponto (o perfil normal é a referência certa do chão)
import re
fot = {}
for f in sorted(glob.glob(EV + sys.argv[1] + '_*.png')):
    m = re.match(sys.argv[1] + r'_(fraco|normal)_(.*)\.png', os.path.basename(f))
    if not m: continue
    im = Image.open(f).convert('RGB'); w, h = im.size
    r, g, b = im.crop((int(w * .31), int(h * .61), int(w * .69), int(h * .78))).resize((1, 1), Image.BOX).getpixel((0, 0))
    fot.setdefault(m.group(2), {})[m.group(1)] = r - b
print('\nponto                      R-B fraco  R-B normal  diferenca  (passa: |dif| <= 12)')
for k, v in fot.items():
    if 'fraco' in v and 'normal' in v:
        d = v['fraco'] - v['normal']; print('%-26s %+9d  %+10d  %+9d  %s' % (k, v['fraco'], v['normal'], d, 'OK' if abs(d) <= 12 else 'DIFERENTE (nevoa)'))
