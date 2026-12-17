# 29/10/2026 — estampas da Quebrada Store com o logo Reelo Wear no lugar das marcas (mesma cor/lugar/tamanho do original)
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageFont
import logo_reelo as L
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/logos/"
F1 = os.path.join(L.F, 'LilitaOne-Regular.ttf'); F2 = os.path.join(L.F, 'PermanentMarker-Regular.ttf')
def hx(s): s = s.lstrip('#'); return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def colar(base, im, cx, cy, larg):
    im = im.copy(); r = larg / im.width; im = im.resize((int(im.width * r), int(im.height * r)), Image.LANCZOS)
    base.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))


# Q3 (no lugar de LACOSTE SPORTSWEAR universitário): REELO WEAR branco grande + filetes e "SPORTSWEAR" verde-oliva
W, H = 2000, 800; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
BR = hx('#EEF1F0'); VD = hx('#7E8A6A')
colar(im, L.logo(BR, 'linha', 400), W / 2, 260, 1900)
f = ImageFont.truetype(F1, 90); d.text((W / 2, 600), 'SPORTSWEAR', font=f, fill=VD, anchor='mm')
tw = d.textlength('SPORTSWEAR', font=f)
for x0, x1 in ((140, W / 2 - tw / 2 - 40), (W / 2 + tw / 2 + 40, W - 140)): d.line([(x0, 600), (x1, 600)], fill=VD, width=10)
im.crop(im.getbbox()).save(D + 'Q3_peito.png')

# Q4 (no lugar do swoosh+jumpman+AIR): coroa marinho grande, "REELO WEAR" branco por cima, "R E E L O" marinho embaixo
NV = hx('#2B3550'); BC = hx('#F4F6F6')
W, H = 2400, 1500; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
colar(im, L.logo(NV, 'coroa', 1000), W / 2, 640, 1250)
colar(im, L.logo(BC, 'linha', 300), W / 2, 820, 760)
f = ImageFont.truetype(F1, 150); d.text((W / 2, 1300), 'R   E   E   L   O', font=f, fill=NV, anchor='mm')
im.crop(im.getbbox()).save(D + 'Q4_peito.png')
L.logo(NV, 'coroa', 400, D + 'Q4_coroa_peq.png')

# Q5 (no lugar de PUMA + BMW M Motorsport): coroa branca e REELO WEAR branco pequeno com "Motorsport"
BR5 = hx('#E5E6E6')
L.logo(BR5, 'coroa', 400, D + 'Q5_coroa.png')
W, H = 1600, 700; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
colar(im, L.logo(BR5, 'empilhado', 600), W / 2, 280, 520)
f = ImageFont.truetype(F1, 110); d.text((W / 2, 620), 'Motorsport', font=f, fill=BR5, anchor='mm')
im.crop(im.getbbox()).save(D + 'Q5_motorsport.png')

# Q6 (no lugar do jacaré + LACOSTE PARIS): coroa verde e "REELO WEAR" grafite pequeno
VD6 = hx('#2E6B3F'); GR6 = hx('#313337')
W, H = 1400, 1000; im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
colar(im, L.logo(VD6, 'coroa', 600), W / 2, 300, 700)
colar(im, L.logo(GR6, 'linha', 300), W / 2, 760, 1300)
im.crop(im.getbbox()).save(D + 'Q6_peito.png')
print('logos ok')
