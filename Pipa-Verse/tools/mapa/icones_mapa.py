# Ícones novos do mapa (08/10/2026): glifo branco em fundo transparente, 128 px, no mesmo padrão dos de
# Assets/PipaVerse/Texturas/icones (o círculo colorido de fundo é desenhado pelo GpsMapa). Desenho 4x maior e reduzido (borda lisa).
import math, os, sys
from PIL import Image, ImageDraw

S = 512; B = (255, 255, 255, 255)
SAIDA = sys.argv[1] if len(sys.argv) > 1 else "."

def novo():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)

def salvar(im, nome):
    im.resize((128, 128), Image.LANCZOS).save(os.path.join(SAIDA, nome + ".png"))

def tesoura():
    im, d = novo()
    for sx in (-1, 1):   # lâminas cruzadas
        d.line([(256 + sx * 150, 70), (256 - sx * 60, 330)], fill=B, width=44)
    for cx in (176, 336):  # argolas
        d.ellipse([cx - 62, 330, cx + 62, 454], outline=B, width=36)
    d.ellipse([240, 250, 272, 282], fill=(0, 0, 0, 0))
    salvar(im, "barbearia")

def trofeu():
    im, d = novo()
    d.pieslice([126, 40, 386, 330], 0, 180, fill=B); d.rectangle([126, 40, 386, 185], fill=B)
    for cx, a in ((126, 90), (386, -90)):
        d.arc([cx - 70, 80, cx + 70, 230], 90 if cx < 256 else -90, 270 if cx < 256 else 90, fill=B, width=26)
    d.rectangle([228, 320, 284, 400], fill=B); d.rounded_rectangle([156, 396, 356, 450], 14, fill=B)
    salvar(im, "arena")

def estatua():
    im, d = novo()
    d.ellipse([214, 40, 298, 124], fill=B)                       # cabeça
    d.rounded_rectangle([196, 132, 316, 300], 40, fill=B)        # corpo
    d.line([(306, 160), (400, 90)], fill=B, width=36)             # braço erguido
    d.rectangle([150, 330, 362, 380], fill=B); d.rectangle([120, 396, 392, 456], fill=B)   # pedestal
    salvar(im, "estatua")

def predios():
    im, d = novo()
    d.rectangle([90, 200, 210, 460], fill=B); d.rectangle([226, 70, 330, 460], fill=B); d.rectangle([346, 250, 430, 460], fill=B)
    for x in (110, 160):
        for y in range(230, 440, 50): d.rectangle([x, y, x + 30, y + 26], fill=(0, 0, 0, 0))
    for x in (244, 290):
        for y in range(100, 440, 50): d.rectangle([x, y, x + 24, y + 26], fill=(0, 0, 0, 0))
    salvar(im, "centro")

def torre():
    im, d = novo()
    d.polygon([(200, 470), (216, 120), (296, 120), (312, 470)], fill=B); d.rectangle([248, 30, 264, 125], fill=B)
    for y in range(150, 450, 44): d.rectangle([232, y, 280, y + 20], fill=(0, 0, 0, 0))
    salvar(im, "torre")

def laje():
    im, d = novo()
    d.rectangle([80, 300, 250, 450], fill=B); d.rectangle([262, 300, 432, 450], fill=B); d.rectangle([150, 150, 362, 288], fill=B)
    d.rectangle([110, 330, 160, 380], fill=(0, 0, 0, 0)); d.rectangle([340, 330, 390, 380], fill=(0, 0, 0, 0)); d.rectangle([230, 190, 282, 240], fill=(0, 0, 0, 0))
    d.line([(150, 140), (362, 140)], fill=B, width=18)
    salvar(im, "laje_nova")

def martelo():
    im, d = novo()
    d.line([(150, 440), (330, 200)], fill=B, width=44)
    d.polygon([(240, 120), (360, 40), (450, 160), (330, 240)], fill=B)
    salvar(im, "materiais")

def arvore():
    im, d = novo()
    d.ellipse([110, 40, 402, 330], fill=B); d.rectangle([228, 300, 284, 460], fill=B)
    salvar(im, "parque")

def nota():
    im, d = novo()
    d.ellipse([110, 330, 230, 430], fill=B); d.ellipse([290, 290, 410, 390], fill=B)
    d.rectangle([200, 100, 230, 380], fill=B); d.rectangle([380, 60, 410, 340], fill=B)
    d.polygon([(200, 100), (410, 60), (410, 130), (200, 170)], fill=B)
    salvar(im, "palco")

def vento():
    im, d = novo()
    for y, x1, r in ((150, 330, 60), (260, 400, 50), (370, 290, 45)):
        d.line([(70, y), (x1, y)], fill=B, width=34)
        d.arc([x1 - r, y - 2 * r, x1 + r, y], -90, 120, fill=B, width=34)
    salvar(im, "praca_vento")

def skate():
    im, d = novo()
    d.rounded_rectangle([60, 210, 452, 290], 40, fill=B)
    for cx in (150, 362): d.ellipse([cx - 46, 300, cx + 46, 392], fill=B)
    salvar(im, "skate")

def bola():
    im, d = novo()
    d.ellipse([70, 70, 442, 442], fill=B)
    o = (0, 0, 0, 0)
    d.line([(256, 70), (256, 442)], fill=o, width=18); d.line([(70, 256), (442, 256)], fill=o, width=18)
    d.arc([-60, 110, 190, 400], -60, 60, fill=o, width=18); d.arc([322, 110, 572, 400], 120, 240, fill=o, width=18)
    salvar(im, "basquete")

def estrela():
    im, d = novo()
    pts = []
    for i in range(10):
        r = 200 if i % 2 == 0 else 85; a = -math.pi / 2 + i * math.pi / 5
        pts.append((256 + r * math.cos(a), 266 + r * math.sin(a)))
    d.polygon(pts, fill=B)
    salvar(im, "hall_fama")

def ondas():
    im, d = novo()
    for y in (170, 270, 370):
        for k in range(4):
            x = 60 + k * 100
            d.arc([x, y - 40, x + 100, y + 40], 180 if k % 2 == 0 else 0, 360 if k % 2 == 0 else 180, fill=B, width=32)
    salvar(im, "lago")

def prancheta():
    im, d = novo()
    d.rounded_rectangle([120, 80, 392, 460], 30, fill=B); d.rounded_rectangle([196, 50, 316, 120], 20, fill=B)
    for y in (190, 270, 350): d.rectangle([170, y, 342, y + 26], fill=(0, 0, 0, 0))
    salvar(im, "inscricao")

def ferramenta_pipa():
    im, d = novo()   # pipa com um "+" (conserto)
    d.polygon([(220, 50), (360, 200), (220, 390), (80, 200)], fill=B)
    d.rectangle([340, 330, 470, 370], fill=B); d.rectangle([385, 285, 425, 415], fill=B)
    salvar(im, "conserto_pipa")

for f in (tesoura, trofeu, estatua, predios, torre, laje, martelo, arvore, nota, vento, skate, bola, estrela, ondas, prancheta, ferramenta_pipa):
    f()
print("ok")
