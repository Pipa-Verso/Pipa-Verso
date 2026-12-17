# 29/10/2026 — logos Reelo Wear dos tênis e chinelos (no lugar de swoosh / jacaré / PUMA+puma)
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageFont
import logo_reelo as L
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/logos/"
F1 = os.path.join(L.F, 'LilitaOne-Regular.ttf')
for nome, cor in (('T_coroa_branca', (242, 242, 240)), ('T_coroa_preta', (22, 22, 22)), ('T_coroa_vermelha', (168, 40, 36)), ('T_coroa_verde', (40, 110, 62))):
    L.logo(cor, 'coroa', 400, D + nome + '.png')
# T3: plaquinha branca com a coroa verde (no lugar do retângulo branco com o jacaré)
im = Image.new('RGBA', (600, 400), (244, 242, 236, 255)); im.alpha_composite(L.logo((40, 110, 62), 'coroa', 300).resize((420, 252)), (90, 74)); im.save(D + 'T3_placa.png')
# T6: REELO grande + coroa (no lugar de PUMA + o puma), branco
W, H = 1700, 520; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.text((40, H / 2), 'REELO', font=ImageFont.truetype(F1, 360), fill=(242, 242, 240, 255), anchor='lm')
c = L.logo((242, 242, 240), 'coroa', 400); c = c.resize((int(c.width * 1.1), int(c.height * 1.1))); im.alpha_composite(c, (W - c.width - 20, 60))
im = im.crop(im.getbbox()); im.save(D + 'T6_strap.png'); print('T6', im.size)
