# Chuva etapa 2: texturas geradas (gota fina, respingo) e ícones do relógio (nuvem, chuva, tempestade) — brancos, alfa suave.
import math, os
from PIL import Image, ImageDraw, ImageFilter
B = r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera2/Resources"
# gota: risco fino (perfil gaussiano na largura, some nas pontas) — o comprimento vem do Stretched Billboard
W, H = 32, 256
im = Image.new("RGBA", (W, H))
px = im.load()
for y in range(H):
    v = y / (H - 1)
    ponta = min(1.0, v / 0.25) * min(1.0, (1 - v) / 0.12)          # some em cima (rastro) e embaixo
    ponta = ponta ** 1.3
    for x in range(W):
        u = (x + 0.5) / W - 0.5
        a = math.exp(-(u / 0.13) ** 2) * ponta
        px[x, y] = (255, 255, 255, int(255 * max(0, min(1, a))))
im.save(os.path.join(B, "Clima/gota_chuva.png"))
# respingo: coroa de gotículas + anel fino (visto de lado/cima, billboard)
S = 256; im = Image.new("RGBA", (S, S)); d = ImageDraw.Draw(im)
c = S / 2
d.ellipse([c - 70, c - 22 + 40, c + 70, c + 22 + 40], outline=(255, 255, 255, 150), width=6)   # anel no chão
import random; random.seed(7)
for i in range(14):
    ang = math.pi * (0.08 + 0.84 * i / 13)
    r = random.uniform(55, 95)
    x = c + math.cos(ang) * r * 1.1; y = c + 40 - math.sin(ang) * r
    rr = random.uniform(5, 10)
    d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(255, 255, 255, 210))
    d.line([c + math.cos(ang) * 30, c + 40 - math.sin(ang) * 18, x, y], fill=(255, 255, 255, 110), width=5)
im = im.filter(ImageFilter.GaussianBlur(2.2))
im.resize((64, 64), Image.LANCZOS).save(os.path.join(B, "Clima/respingo_chuva.png"))
# ícones (brancos, 128 px, desenhados em 512 e reduzidos)
def nuvem(d, dx=0, dy=0, s=1.0):
    for (x, y, r) in [(170, 290, 80), (250, 230, 110), (345, 275, 90), (395, 320, 60), (120, 330, 55)]:
        d.ellipse([dx + (x - r) * s, dy + (y - r) * s, dx + (x + r) * s, dy + (y + r) * s], fill=(255, 255, 255, 255))
    d.rounded_rectangle([dx + 70 * s, dy + 300 * s, dx + 450 * s, dy + 385 * s], radius=42 * s, fill=(255, 255, 255, 255))
def salvar(im, nome):
    im.resize((128, 128), Image.LANCZOS).save(os.path.join(B, "Icones", nome))
im = Image.new("RGBA", (512, 512)); d = ImageDraw.Draw(im); nuvem(d, 0, 20); salvar(im, "clima_nublado.png")
im = Image.new("RGBA", (512, 512)); d = ImageDraw.Draw(im); nuvem(d, 0, -40)
for x in (150, 250, 350):
    d.line([x + 20, 390, x - 10, 470], fill=(255, 255, 255, 255), width=30)
salvar(im, "clima_chuva.png")
im = Image.new("RGBA", (512, 512)); d = ImageDraw.Draw(im); nuvem(d, 0, -50)
d.polygon([(275, 330), (195, 440), (255, 440), (220, 510), (330, 395), (268, 395), (310, 330)], fill=(255, 255, 255, 255))
salvar(im, "clima_tempestade.png")
print("ok")
