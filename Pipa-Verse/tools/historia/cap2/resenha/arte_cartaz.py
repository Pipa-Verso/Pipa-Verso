# 18/10/2026 — gancho do Capítulo 2 (Bíblia: "Um cartaz anuncia o Campeonato da Vila do Alto. Inscrições para equipes de cinco.").
# Arte do cartaz A2 (impresso em gráfica de bairro, papel couché fino). Só fatos da Bíblia: nome do campeonato, equipes de cinco,
# inscrição na Praça do Vento (missão 4.1), troféu Pipinha Amarela (Vila do Alto). Sem data (a Bíblia não dá).
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math, os, random
random.seed(5)
W, H = 1400, 1980   # proporção A2 (420 × 594 mm)
im = Image.new("RGB", (W, H), (250, 196, 30))
d = ImageDraw.Draw(im)
F = "C:/Windows/Fonts/"
def fonte(n, t):
    for f in (n, "arialbd.ttf"):
        try: return ImageFont.truetype(F + f, t)
        except OSError: pass
impact = lambda t: fonte("impact.ttf", t)
arial = lambda t: fonte("arialbd.ttf", t)

# fundo: raios de sol saindo do centro de cima (amarelo/laranja), céu azul embaixo
cx, cy = W // 2, 640
for k in range(36):
    a0, a1 = 2 * math.pi * k / 36, 2 * math.pi * (k + 0.5) / 36
    d.polygon([(cx, cy), (cx + 3000 * math.cos(a0), cy + 3000 * math.sin(a0)), (cx + 3000 * math.cos(a1), cy + 3000 * math.sin(a1))], fill=(246, 168, 24))
d.rectangle([0, 1250, W, H], fill=(30, 110, 200))
# pipas no céu (linhas finas até embaixo)
def pipa(x, y, s, cor, cor2, ang=0):
    pts = [(0, -1.0), (0.62, 0), (0, 1.2), (-0.62, 0)]
    ca, sa = math.cos(ang), math.sin(ang)
    P = [(x + s * (px * ca - py * sa), y + s * (px * sa + py * ca)) for px, py in pts]
    d.polygon(P, fill=cor, outline=(30, 30, 30))
    d.polygon([P[0], P[1], (x, y)], fill=cor2); d.polygon([P[2], P[3], (x, y)], fill=cor2)
    d.line([P[0], P[2]], fill=(60, 40, 20), width=4); d.line([P[1], P[3]], fill=(60, 40, 20), width=4)
    rx, ry = P[2]
    for j in range(7):
        d.line([(rx + 6 * math.sin(j), ry + j * s * 0.25), (rx + 6 * math.sin(j + 1), ry + (j + 1) * s * 0.25)], fill=(220, 30, 40) if j % 2 else (255, 255, 255), width=8)
    return P[2]
for (x, y, s, c1, c2, a) in ((175, 560, 80, (220, 30, 40), (255, 255, 255), -0.3), (1225, 540, 72, (40, 160, 70), (255, 230, 0), 0.25),
                            (1180, 860, 60, (30, 90, 200), (255, 255, 255), 0.1), (200, 900, 55, (140, 40, 160), (255, 160, 0), -0.15)):
    b = pipa(x, y, s, c1, c2, a); d.line([b, (W // 2 + (x - W // 2) * 0.5, 1090)], fill=(40, 40, 40), width=2)   # a linha some atrás das lajes

for i in range(6):   # silhueta das lajes da Vila, em pé na faixa das inscrições
    x = i * 260 - 40; h = 60 + (i * 53) % 70
    d.rectangle([x, 1095 - h, x + 230, 1095], fill=(24, 60, 120))
    d.rectangle([x + 30, 1095 - h - 30, x + 90, 1095 - h], fill=(24, 60, 120))   # caixa d'água

# pipinha amarela (o troféu) grande no meio
P = [(cx, 420), (cx + 150, 640), (cx, 900), (cx - 150, 640)]
d.polygon([(px + 10, py + 12) for px, py in P], fill=(150, 90, 0))
d.polygon(P, fill=(255, 222, 40), outline=(120, 70, 0)); d.line([P[0], P[2]], fill=(150, 90, 0), width=8); d.line([P[1], P[3]], fill=(150, 90, 0), width=8)
d.polygon([P[0], P[1], (cx, 640)], fill=(255, 238, 120))

def texto(y, s, f, cor, contorno=(20, 20, 20), sw=8):
    w = d.textlength(s, font=f); d.text(((W - w) / 2, y), s, font=f, fill=cor, stroke_width=sw, stroke_fill=contorno)

texto(60, "CAMPEONATO", impact(190), (255, 255, 255))
texto(250, "DA VILA DO ALTO", impact(120), (220, 30, 40), (255, 255, 255), 7)
texto(960, "TROFÉU PIPINHA AMARELA", impact(92), (255, 255, 255))
# faixa das inscrições
d.rectangle([0, 1090, W, 1235], fill=(220, 30, 40)); d.rectangle([0, 1090, W, 1100], fill=(255, 255, 255)); d.rectangle([0, 1225, W, 1235], fill=(255, 255, 255))
texto(1110, "INSCRIÇÕES ABERTAS", impact(105), (255, 255, 255), (120, 10, 20), 5)
texto(1330, "EQUIPES DE 5", impact(170), (255, 222, 40), (10, 30, 70), 9)
texto(1540, "Inscreva sua equipe na", arial(66), (255, 255, 255), (10, 30, 70), 4)
texto(1625, "PRAÇA DO VENTO", impact(130), (255, 255, 255), (10, 30, 70), 7)
texto(1810, "Traga o nome da equipe e a bandeira", arial(52), (230, 240, 255), (10, 30, 70), 3)

# impressão de gráfica barata: leve granulado e pontos de tinta
px = im.load()
for _ in range(60000):
    x, y = random.randrange(W), random.randrange(H); r, g, b = px[x, y]; k = random.randint(-14, 14)
    px[x, y] = (max(0, min(255, r + k)), max(0, min(255, g + k)), max(0, min(255, b + k)))
im = im.filter(ImageFilter.GaussianBlur(0.8))
saida = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cartaz_campeonato.png")
im.save(saida); print(saida)
