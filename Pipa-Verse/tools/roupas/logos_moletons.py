# 29/10/2026 — logos Reelo Wear dos moletons (no lugar de Nike / Lacoste / Puma x Ferrari, mesma cor e lugar)
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageFont
import logo_reelo as L
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/logos/"
F1 = os.path.join(L.F, 'LilitaOne-Regular.ttf')


def hx(s):
    s = s.lstrip('#'); return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def colar(base, im, cx, cy, larg):
    r = larg / im.width; im = im.resize((int(im.width * r), int(im.height * r)), Image.LANCZOS)
    base.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))


# M4 careca (no lugar do swoosh + NIKE pequeno, branco): coroa + REELO WEAR em linha, branco
L.logo(hx('#F2F2F2'), 'linha', 300, D + 'M4_peito.png')
# M5 zíper com capuz (no lugar do jacaré verde): coroa verde
L.logo(hx('#2E7D46'), 'coroa', 400, D + 'M5_coroa.png')
# M6 capuz vermelho (no lugar do escudo amarelo do cavalo): escudo amarelo com filete preto, coroa e REELO pretos
W, H = 1000, 1300; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
esc = [(60, 40), (940, 40), (940, 760), (500, 1260), (60, 760)]
d.polygon(esc, fill=hx('#1A1A1A'))
d.polygon([(95, 75), (905, 75), (905, 745), (500, 1205), (95, 745)], fill=hx('#FFC800'))
colar(im, L.logo(hx('#141414'), 'coroa', 800), W / 2, 470, 640)
f = ImageFont.truetype(F1, 170); d.text((W / 2, 870), 'REELO', font=f, fill=hx('#141414'), anchor='mm')
im.save(D + 'M6_escudo.png')
L.logo(hx('#F2F2F2'), 'coroa', 400, D + 'M6_coroa_manga.png')
print('logos moletons ok')
