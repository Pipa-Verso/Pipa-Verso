"""P08 — 'textura bugada': procura FAIXAS/BLOCOS (salto de cor entre faixas horizontais de 12 px na janela do chão) e CINTILAÇÃO
(diferença média entre 2 quadros iguais tirados 1 s depois). Uso: python faixas.py foto.png [foto_1s_depois.png]"""
import sys
from PIL import Image
def janela(p):
    im = Image.open(p).convert('RGB'); w, h = im.size
    return im.crop((int(w * .2), int(h * .45), int(w * .8), int(h * .9)))
a = janela(sys.argv[1]); w, h = a.size; L = a.convert('L')
med = []
for y in range(0, h - 12, 12):
    faixa = L.crop((0, y, w, y + 12)); med.append(sum(faixa.getdata()) / (w * 12))
salto = max(abs(med[i + 1] - med[i]) for i in range(len(med) - 1))
cel = []
for x in range(0, w - 40, 40):                       # blocos: média por bloco 40x40 contra os vizinhos
    for y in range(0, h - 40, 40):
        cel.append(((x, y), sum(L.crop((x, y, x + 40, y + 40)).getdata()) / 1600))
dic = dict(cel); bloco = 0
for (x, y), v in cel:
    viz = [dic[k] for k in ((x + 40, y), (x, y + 40)) if k in dic]
    if viz: bloco = max(bloco, max(abs(v - u) for u in viz))
out = 'faixa_max %.1f  bloco_max %.1f' % (salto, bloco)
if len(sys.argv) > 2:
    b = janela(sys.argv[2]).convert('L'); da = list(L.getdata()); db = list(b.getdata())
    out += '  cintilacao %.2f' % (abs(sum(da) / len(da) - sum(db) / len(db)))
print(out)
