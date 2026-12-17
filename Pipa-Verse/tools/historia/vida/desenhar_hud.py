# 16/10/2026 — HUD do status do jogador igual à imagem do Eduardo (retrato + vida + Réelo Coin à esquerda, Réelo Rubi no
# alto do meio). Medidas tiradas da imagem dele (1600×900) e convertidas para a referência do HUD (1280×720, ×0,8).
# Cada peça é desenhada 4× maior (nitidez) e o Unity mostra no tamanho de referência.
import os, math
from PIL import Image, ImageDraw, ImageFilter

K = 4
SAIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "novo", "Hud")
os.makedirs(SAIDA, exist_ok=True)

NAVY = (44, 51, 88, 245)        # corpo das pílulas (amostra 44,52,88)
NAVY_ESC = (40, 44, 80, 255)     # círculo do coração (44,42,79)
CIRC = (58, 82, 126, 255)        # círculo das pipas (60,84,128 / 38,79,133)
BORDA = (62, 92, 140, 255)       # contorno azul mais claro (47,80,133 / 58,87,131)
TRILHO = (68, 64, 63, 255)       # parte vazia da barra (68,64,63)


def nova(w, h):
    im = Image.new("RGBA", (w * K, h * K), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def pilula(d, x0, y0, x1, y1, cor, borda=None, lb=0):
    r = (y1 - y0) / 2
    if borda:
        d.rounded_rectangle([x0 * K, y0 * K, x1 * K, y1 * K], radius=r * K, fill=borda)
        d.rounded_rectangle([(x0 + lb) * K, (y0 + lb) * K, (x1 - lb) * K, (y1 - lb) * K], radius=(r - lb) * K, fill=cor)
    else:
        d.rounded_rectangle([x0 * K, y0 * K, x1 * K, y1 * K], radius=r * K, fill=cor)


def circulo(d, cx, cy, r, cor, borda=None, lb=0):
    if borda:
        d.ellipse([(cx - r) * K, (cy - r) * K, (cx + r) * K, (cy + r) * K], fill=borda)
        r -= lb
    d.ellipse([(cx - r) * K, (cy - r) * K, (cx + r) * K, (cy + r) * K], fill=cor)


def coracao(im, cx, cy, s):
    """Coração vermelho (246,65,84) com brilho, s = largura em px de referência."""
    w = int(s * K); camada = Image.new("RGBA", (w, w), (0, 0, 0, 0)); d = ImageDraw.Draw(camada)
    pts = []
    for i in range(200):
        t = math.pi * 2 * i / 200
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append(((x / 34 + 0.5) * w, (0.47 - y / 34) * w))
    d.polygon(pts, fill=(238, 52, 70, 255))
    brilho = Image.new("RGBA", (w, w), (0, 0, 0, 0)); db = ImageDraw.Draw(brilho)
    db.ellipse([w * 0.2, w * 0.17, w * 0.42, w * 0.36], fill=(255, 150, 160, 170))
    camada = Image.alpha_composite(camada, brilho.filter(ImageFilter.GaussianBlur(w * 0.03)))
    mascara = Image.new("L", (w, w), 0); ImageDraw.Draw(mascara).polygon(pts, fill=255)
    camada.putalpha(Image.composite(camada.getchannel("A"), mascara, mascara))
    im.alpha_composite(camada, (int((cx - s / 2) * K), int((cy - s / 2) * K)))


def estrela(d, cx, cy, r, cor):
    pts = []
    for i in range(8):
        a = math.pi / 4 * i - math.pi / 2
        rr = r if i % 2 == 0 else r * 0.32
        pts.append(((cx + rr * math.cos(a)) * K, (cy + rr * math.sin(a)) * K))
    d.polygon(pts, fill=cor)


def pipa(im, cx, cy, s, claro, medio, escuro, linha, estrelas, giro=18):
    """Pipa losango em 4 faces (cima mais clara), varetas, rabiola com lacinhos e brilhos — como na imagem (inclinada)."""
    final = im
    im = Image.new("RGBA", final.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    t = (cx, cy - s * 0.52); b = (cx + s * 0.02, cy + s * 0.42); e = (cx - s * 0.36, cy - s * 0.12); di = (cx + s * 0.36, cy - s * 0.12)
    m = (cx, cy - s * 0.12)
    P = lambda *pp: [(x * K, y * K) for x, y in pp]
    # rabiola: linha curva para baixo à direita com dois lacinhos
    rab = [(b[0] + s * 0.02 * i, b[1] + s * 0.07 * i + s * 0.012 * i * i) for i in range(6)]
    d.line(P(*rab), fill=linha, width=max(2, int(s * 0.04 * K)))
    for (x, y) in rab[2::2]:
        d.polygon(P((x - s * 0.07, y - s * 0.04), (x, y), (x - s * 0.07, y + s * 0.04)), fill=escuro)
        d.polygon(P((x + s * 0.07, y - s * 0.04), (x, y), (x + s * 0.07, y + s * 0.04)), fill=escuro)
    d.polygon(P(t, e, m), fill=claro)
    d.polygon(P(t, di, m), fill=medio)
    d.polygon(P(e, b, m), fill=medio)
    d.polygon(P(di, b, m), fill=escuro)
    d.line(P(t, b), fill=linha, width=max(2, int(s * 0.03 * K)))
    d.line(P(e, di), fill=linha, width=max(2, int(s * 0.03 * K)))
    d.line(P(t, e, b, di, t), fill=linha, width=max(2, int(s * 0.035 * K)), joint="curve")
    im = im.rotate(giro, resample=Image.BICUBIC, center=(cx * K, cy * K))
    d = ImageDraw.Draw(im)
    for (x, y, r) in estrelas:
        estrela(d, cx + x * s, cy + y * s, r * s, (255, 214, 92, 255))
    final.alpha_composite(im)


# ------------------------------------------------ vida: 254×29 (círculo do coração à esquerda, trilho escuro à direita)
W, H = 260, 36
im, d = nova(W, H)
pilula(d, 8, 3, 258, 33, NAVY, BORDA, 2)
circulo(d, 18, 18, 17, NAVY_ESC, BORDA, 2)
coracao(im, 18, 18.5, 19)
pilula(d, 40, 9, 250, 27, TRILHO)
im.save(os.path.join(SAIDA, "hud_vida.png"))
# preenchimento verde (estica pela largura): pílula verde com brilho
im, d = nova(40, 18)
pilula(d, 0, 0, 40, 18, (52, 246, 70, 255))
d.rounded_rectangle([3 * K, 2 * K, 37 * K, 7 * K], radius=2.5 * K, fill=(120, 255, 130, 110))
im.save(os.path.join(SAIDA, "hud_vida_cheio.png"))

# ------------------------------------------------ Réelo Coin: círculo com a pipa amarela + pílula
W, H = 176, 40
im, d = nova(W, H)
pilula(d, 18, 4, 174, 36, NAVY, BORDA, 2)
circulo(d, 20, 20, 19, CIRC, BORDA, 1.5)
pipa(im, 19, 18, 36, (255, 220, 70, 255), (250, 190, 40, 255), (230, 150, 30, 255), (200, 120, 30, 255),
     [(0.42, 0.18, 0.11), (0.3, 0.38, 0.08)])
im.save(os.path.join(SAIDA, "hud_coin.png"))

# ------------------------------------------------ Réelo Rubi: círculo com a pipa vermelha + pílula
W, H = 170, 42
im, d = nova(W, H)
pilula(d, 18, 4, 168, 38, NAVY, BORDA, 2)
circulo(d, 21, 21, 20, CIRC, BORDA, 1.5)
pipa(im, 21, 18, 38, (250, 70, 70, 255), (225, 35, 45, 255), (180, 20, 35, 255), (150, 15, 30, 255),
     [(0.38, 0.12, 0.09), (0.18, 0.36, 0.08), (-0.34, 0.3, 0.08)])
im.save(os.path.join(SAIDA, "hud_rubi.png"))

# ------------------------------------------------ moldura do retrato: quadrado arredondado azul-marinho (miolo vazado)
S = 84
im, d = nova(S, S)
d.rounded_rectangle([0, 0, S * K, S * K], radius=14 * K, fill=(36, 52, 92, 255))
d.rounded_rectangle([1.5 * K, 1.5 * K, (S - 1.5) * K, (S - 1.5) * K], radius=13 * K, fill=(52, 72, 120, 255))
d.rounded_rectangle([5 * K, 5 * K, (S - 5) * K, (S - 5) * K], radius=10 * K, fill=(0, 0, 0, 0))
im.save(os.path.join(SAIDA, "hud_retrato_moldura.png"))
# máscara do retrato (miolo arredondado)
im, d = nova(S - 10, S - 10)
d.rounded_rectangle([0, 0, (S - 10) * K, (S - 10) * K], radius=10 * K, fill=(255, 255, 255, 255))
im.save(os.path.join(SAIDA, "hud_retrato_mascara.png"))
print("ok")
