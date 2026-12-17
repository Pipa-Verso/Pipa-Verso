# 30/10/2026 — fitas de letreiro do conjunto 6 (LOLANTA/SWIR -> REELO WEAR): 1 período da fita (repete no shader). Fonte livre (OFL).
from PIL import Image, ImageDraw, ImageFont
import os
F = r"D:/Pipa Verse/Pipa-Verse/tools/fachadas/fontes/LilitaOne-Regular.ttf"
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"
def fita(nome, fundo, letra, W=1024, H=128, txt='REELO WEAR'):
    im = Image.new('RGBA', (W, H), fundo); d = ImageDraw.Draw(im)
    f = ImageFont.truetype(F, int(H * 0.72))
    d.text((W / 2, H * 0.53), txt, font=f, fill=letra, anchor='mm')
    im.save(D + nome); print(D + nome)
V = {'rosa': ('#E8F23A', '#F0399A'), 'lilas': ('#B4F23C', '#9A7CD6'), 'verde': ('#A98BE0', '#4BE33A'), 'azul': ('#F0479A', '#2EA6E8')}
for k, (fu, le) in V.items(): fita(f'A6_fita_{k}.png', fu, le)
fita('A6_faixa_top.png', '#141414', '#F4F4F4', W=1024, H=160, txt='REELO WEAR')
