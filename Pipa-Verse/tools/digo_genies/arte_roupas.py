# 30/10/2026 — artes das roupas do Digo (ref Npcs/DIgo 2): estampa corrida da bermuda (fundo vinho, manchas vermelhas,
# grafite e cinza, "M" brancos com sombra) em ladrilho sem emenda, e a coroa Reelo azul do tênis (no lugar do swoosh).
import os, sys, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import logo_reelo as L
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/arte/"
W = 1600                      # ladrilho de 0,20 m (8 px/mm)
rnd = random.Random(7)
im = Image.new('RGBA', (W, W), (94, 18, 32, 255))
# manchas em zigue-zague (como na referência): traços grossos quebrados
CORES = [(176, 30, 42, 255), (176, 30, 42, 255), (58, 47, 56, 255), (154, 150, 160, 255)]
def manchas(d, c):
    for _ in range(70):
        x, y = rnd.uniform(0, W), rnd.uniform(0, W); cor = rnd.choice(CORES)
        pts = [(x, y)]
        for k in range(rnd.randint(3, 5)):
            x += rnd.uniform(60, 150) * rnd.choice((-1, 1)); y += rnd.uniform(40, 120) * (1 if k % 2 else -1); pts.append((x, y))
        larg = rnd.randint(22, 44)
        for ox in (-W, 0, W):
            for oy in (-W, 0, W):
                d.line([(px + ox + W, py + oy + W) for px, py in pts], fill=cor, width=larg, joint='curve')
cam = Image.new('RGBA', (W * 3, W * 3), (0, 0, 0, 0)); manchas(ImageDraw.Draw(cam), cam)
im.alpha_composite(cam.crop((W, W, 2 * W, 2 * W)))
# letras M angulosas (polígono com chanfro, como na referência): 5 colunas x 6 linhas, linhas alternadas deslocadas
M_ = [(0, 0), (0.22, 0), (0.24, 0.55), (0.42, 0.18), (0.58, 0.18), (0.76, 0.55), (0.78, 0), (1, 0), (0.94, 1), (0.74, 1), (0.5, 0.52), (0.26, 1), (0.06, 1)]
def letra(ang, tam=190):
    t = Image.new('RGBA', (300, 300), (0, 0, 0, 0)); d = ImageDraw.Draw(t)
    def poly(dx, dy, cor):
        d.polygon([(150 - tam / 2 + x * tam + dx, 150 + tam * 0.45 - y * tam * 0.9 + dy) for x, y in M_], fill=cor)
    for k in range(10, 0, -1): poly(k, k, (40, 30, 38, 255) if k > 7 else (150, 150, 162, 255))   # sombra + chanfro
    poly(0, 0, (240, 240, 242, 255))
    return t.rotate(ang, resample=Image.BICUBIC)
let = Image.new('RGBA', (W * 3, W * 3), (0, 0, 0, 0))
for j in range(6):
    for i in range(5):
        x = (i + 0.5 + (0.5 if j % 2 else 0)) * W / 5; y = (j + 0.5) * W / 6
        t = letra(rnd.uniform(-14, 14))
        for ox in (-W, 0, W):
            for oy in (-W, 0, W):
                let.alpha_composite(t, (int(x + ox + W - 150), int(y + oy + W - 150)))
im.alpha_composite(let.crop((W, W, 2 * W, 2 * W)))
im.convert('RGB').save(D + 'Digo_bermuda_M.png')
L.logo((46, 167, 232), 'coroa', 400, D + 'Digo_coroa_azul.png')
print('ok')
