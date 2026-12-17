# 29/10/2026 — logos Reelo Wear dos bonés (no lugar de Jordan / Lacoste / Puma / Tommy / Brooksfield / Nike)
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageFont
import logo_reelo as L
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/logos/"
F1 = os.path.join(L.F, 'LilitaOne-Regular.ttf'); F2 = os.path.join(L.F, 'PermanentMarker-Regular.ttf')
L.logo((240, 240, 240), 'coroa', 400, D + 'N_coroa_branca.png')
L.logo((46, 125, 70), 'coroa', 400, D + 'N_coroa_verde.png')
L.logo((240, 240, 240), 'empilhado', 500, D + 'N6_empilhado.png')
# N4: patch bandeira (moldura marinho, faixas branco/vermelho/branco, REELO em cima e WEAR embaixo, marinho)
W, H = 1400, 1000; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
NV = (27, 38, 77, 255); VM = (178, 34, 46, 255); BR = (244, 243, 238, 255)
d.rectangle((0, 0, W, H), fill=NV)
d.rectangle((60, 200, W - 60, 800), fill=BR); d.rectangle((60, 400, W - 60, 600), fill=VM)
f = ImageFont.truetype(F1, 150)
d.text((W / 2, 105), 'R E E L O', font=f, fill=BR, anchor='mm'); d.text((W / 2, 900), 'W E A R', font=f, fill=BR, anchor='mm')
im.save(D + 'N4_patch.png')
# N5: bordado vermelho "Reelo" em script + "1987"
W, H = 1600, 700; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
VM5 = (190, 32, 44, 255)
d.text((W / 2, 260), 'Reelo', font=ImageFont.truetype(F2, 340), fill=VM5, anchor='mm')
d.text((W / 2, 590), '1987', font=ImageFont.truetype(F1, 170), fill=VM5, anchor='mm')
im.crop(im.getbbox()).save(D + 'N5_bordado.png')
for n in ('N6_empilhado.png', 'N5_bordado.png'):
    print(n, Image.open(D + n).size)
