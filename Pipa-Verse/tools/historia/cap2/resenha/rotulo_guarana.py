# 18/10/2026: rótulo do guaraná fictício (sem marca real) da resenha na laje — imagem 2048×512 para a faixa da garrafa PET de 2 L.
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import os
W, H = 2048, 512
im = Image.new("RGB", (W, H), (22, 120, 48))
d = ImageDraw.Draw(im)
# faixas: verde escuro em cima e embaixo, verde vivo no meio, filete amarelo
d.rectangle([0, 0, W, 70], fill=(10, 70, 28)); d.rectangle([0, H - 70, W, H], fill=(10, 70, 28))
d.rectangle([0, 70, W, 80], fill=(250, 200, 30)); d.rectangle([0, H - 80, W, H - 70], fill=(250, 200, 30))
# frutos de guaraná (vermelho com o "olho" branco e preto), repetidos ao redor
for cx in (150, 1174):   # metades de 1024 px: o rótulo dá a volta na garrafa sem emenda
    for dx, dy, r in ((0, 0, 70), (95, -40, 58), (70, 75, 55)):
        x, y = cx + dx, 256 + dy
        d.ellipse([x - r, y - r, x + r, y + r], fill=(200, 30, 25), outline=(120, 15, 10), width=5)
        d.ellipse([x - r * 0.55, y - r * 0.45, x + r * 0.35, y + r * 0.45], fill=(245, 245, 240))
        d.ellipse([x - r * 0.3, y - r * 0.25, x + r * 0.12, y + r * 0.25], fill=(20, 15, 15))
    d.polygon([(cx - 60, 150), (cx - 150, 110), (cx - 90, 175)], fill=(40, 150, 60))
f = "C:/Windows/Fonts/arialbd.ttf"
big = ImageFont.truetype(f, 120); mid = ImageFont.truetype(f, 60); small = ImageFont.truetype(f, 34)
for x0 in (330, 1354):
    d.text((x0, 130), "GUARANÁ", font=big, fill=(255, 255, 255), stroke_width=6, stroke_fill=(10, 60, 25))
    d.text((x0 + 20, 260), "DO ALTO", font=mid, fill=(250, 200, 30), stroke_width=4, stroke_fill=(10, 60, 25))
    d.text((x0 + 330, 262), "2 L", font=mid, fill=(255, 255, 255))
    d.text((x0 + 20, 345), "REFRIGERANTE · SABOR GUARANÁ", font=small, fill=(230, 240, 230))
im = im.filter(ImageFilter.GaussianBlur(0.6))
saida = os.path.join(os.path.dirname(os.path.abspath(__file__)), "rotulo_guarana.png")
im.save(saida); print(saida)
