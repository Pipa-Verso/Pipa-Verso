# 30/10/2026 — frente/costas dos shorts dos conjuntos Jotaz (meninas): fundo gerado (sem gráficos) + os elementos do molde
# desenhados aqui, no meio da frente de cada perna, 3 cm acima da barra (os cantos da arte caem no arco lateral do short).
# Caixa de projeção do short: x -0,15..0,15, z 0,625..0,860 (texturas, sublim do short).
import sys
from PIL import Image, ImageDraw, ImageFont, ImageOps
A = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"
W, H = 1280, 960; PXM = W / 0.30
def zpx(z): return int(H * (1 - (z - 0.625) / (0.860 - 0.625)))
def upx(x): return int((x + 0.150) / 0.300 * W)
def yinyang(d):
    s = d * 4; im = Image.new('RGBA', (s, s), (0, 0, 0, 0)); g = ImageDraw.Draw(im)
    g.ellipse((0, 0, s - 1, s - 1), fill='white'); g.pieslice((0, 0, s - 1, s - 1), 90, 270, fill='black')
    g.ellipse((s // 4, 0, 3 * s // 4, s // 2), fill='black'); g.ellipse((s // 4, s // 2, 3 * s // 4, s), fill='white')
    r = s // 16
    g.ellipse((s // 2 - r, s // 4 - r, s // 2 + r, s // 4 + r), fill='white'); g.ellipse((s // 2 - r, 3 * s // 4 - r, s // 2 + r, 3 * s // 4 + r), fill='black')
    g.ellipse((0, 0, s - 1, s - 1), outline='black', width=s // 40)
    return im.resize((d, d), Image.LANCZOS)
def texto(t, fonte, alt, cor='white', contorno='black', esp=5, incl=0.25):
    f = ImageFont.truetype(fonte, alt); im = Image.new('RGBA', (1400, 400), (0, 0, 0, 0)); g = ImageDraw.Draw(im)
    g.text((40, 40), t, font=f, fill=cor, stroke_width=esp, stroke_fill=contorno); im = im.crop(im.getbbox())
    return im.transform((im.width + int(im.height * incl) + 4, im.height), Image.AFFINE, (1, incl, -im.height * incl, 0, 1, 0), Image.BICUBIC) if incl else im
def cifrao(alt):
    im = texto('$', r'C:/Windows/Fonts/impact.ttf', alt, cor=(212, 168, 60), contorno=(40, 30, 10), esp=6, incl=0)
    ouro = Image.linear_gradient('L').resize(im.size).point(lambda v: 150 + v * 0.4)
    r, g_, b, a = im.split(); return im
def por(base, im, x, z): base.alpha_composite(im, (upx(x) - im.width // 2, zpx(z) - im.height // 2))
def fazer(n, elementos):
    fundo = Image.open(A + n + '_short_fundo.png').convert('RGBA').resize((W, H))
    Image.Image.save(fundo.convert('RGB'), A + n + '_short_costas.png')
    frente = ImageOps.mirror(fundo)
    for im, x, z in elementos: por(frente, im, x, z)
    frente.convert('RGB').save(A + n + '_short_frente.png')
    frente.convert('RGB').resize((640, 480)).save(A + n + '_short_frente_previa.jpg')
IMP = r'C:/Windows/Fonts/impact.ttf'; SC = r'C:/Windows/Fonts/segoescb.ttf'
reelo = texto('REELO WEAR', IMP, int(0.013 * PXM))
fazer('C1', [(yinyang(int(0.036 * PXM)), -0.068, 0.676), (reelo, 0.068, 0.672)])
fazer('C2', [(cifrao(int(0.060 * PXM)), -0.068, 0.690), (reelo, 0.068, 0.672)])
fazer('C3', [(yinyang(int(0.036 * PXM)), -0.068, 0.676), (reelo, 0.068, 0.672)])
fazer('C4', [(reelo, 0.068, 0.672)])
fazer('C5', [(texto('Chora agora', SC, int(0.014 * PXM), cor='black', contorno='white', esp=4, incl=0), -0.066, 0.690),
             (texto('Ri depois', SC, int(0.016 * PXM), cor='black', contorno='white', esp=4, incl=0), 0.066, 0.692)])
print('ok')
