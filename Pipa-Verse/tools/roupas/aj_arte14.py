# Arte do bordado do short 14: duas margaridas (pétalas brancas bordadas, miolo amarelo) + "FLOWER" escrito à mão.
# Gera Roupas/Meninas/arte/A14_margaridas.png (fundo transparente). Roda fora do Blender (python comum).
import math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/A14_margaridas.png"
W, H = 1200, 900
S = 2                                            # supersample
im = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
random.seed(7)


def petala(cx, cy, ang, comp, larg, cor=(250, 250, 248, 255), contorno=(150, 150, 150, 255)):
    pts = []
    for k in range(40):
        t = 2 * math.pi * k / 40
        x = comp * 0.5 * (1 + math.cos(t)); y = larg * 0.5 * math.sin(t) * (1 - 0.25 * math.cos(t))
        pts.append(((cx + x * math.cos(ang) - y * math.sin(ang)) * S, (cy + x * math.sin(ang) + y * math.cos(ang)) * S))
    d.polygon(pts, fill=cor, outline=contorno, width=3 * S)
    for j in (-0.22, 0.0, 0.22):                 # pontos do bordado (linhas ao longo da pétala)
        a2 = ang + j * larg / comp
        x0, y0 = cx + math.cos(a2) * comp * 0.18, cy + math.sin(a2) * comp * 0.18
        x1, y1 = cx + math.cos(a2) * comp * 0.86, cy + math.sin(a2) * comp * 0.86
        d.line([(x0 * S, y0 * S), (x1 * S, y1 * S)], fill=(214, 214, 212, 255), width=2 * S)


def margarida(cx, cy, R, falta=None):
    n = 15
    for k in range(n):
        a = 2 * math.pi * k / n + random.uniform(-0.06, 0.06)
        if falta and falta[0] < (a % (2 * math.pi)) < falta[1]: continue
        petala(cx, cy, a, R * random.uniform(0.92, 1.05), R * 0.36)
    r = R * 0.36
    d.ellipse([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], fill=(246, 178, 26, 255), outline=(206, 128, 18, 255), width=3 * S)
    for k in range(26):                          # nós franceses do miolo
        a = random.uniform(0, 2 * math.pi); rr = random.uniform(0, r * 0.8)
        x, y = cx + math.cos(a) * rr, cy + math.sin(a) * rr
        d.ellipse([(x - 5) * S, (y - 5) * S, (x + 5) * S, (y + 5) * S], fill=(232, 150, 20, 255))


# na foto: as margaridas são "comidas" de um lado (pétalas faltando)
margarida(330, 300, 205, falta=(2.6, 3.5))
margarida(830, 280, 205, falta=(2.4, 3.3))
fonte = ImageFont.truetype(r"C:/Windows/Fonts/Inkfree.ttf", 230 * S)
txt = "FLOWER"; bb = d.textbbox((0, 0), txt, font=fonte)
x = (W * S - (bb[2] - bb[0])) / 2; y = 600 * S
for dx, dy in ((0, 0), (S * 3, 0), (0, S * 3), (S * 3, S * 3)):     # traço grosso de linha bordada
    d.text((x + dx, y + dy), txt, font=fonte, fill=(24, 26, 32, 255))
im = im.resize((W, H), Image.LANCZOS)
im.save(OUT); print('ok', OUT)
