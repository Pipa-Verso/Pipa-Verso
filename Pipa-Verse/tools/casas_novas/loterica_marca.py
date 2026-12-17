# Lotérica: troca a marca real (CAIXA / "Boletim Oficial" / "Loterias") por marca fictícia
# "LOTÉRICA DA SORTE" com uma pipa no emblema, em verde e amarelo. A textura do modelo está de
# cabeça para baixo (convenção de UV), então tudo é desenhado direito e virado na vertical.
# Uso: python -I loterica_marca.py <atlas_entrada.png> <atlas_saida.png>
import sys
from PIL import Image, ImageDraw, ImageFont, ImageOps

ent, sai = sys.argv[1], sys.argv[2]
img = ImageOps.flip(Image.open(ent).convert("RGB"))     # agora em pé
W, H = img.size
F = "C:/Windows/Fonts/arialbd.ttf"
VERDE, VERDE2, AMARELO, BRANCO = (24, 128, 70), (16, 96, 52), (242, 193, 78), (245, 245, 240)


def caixa_y(y0, y1):  # coordenadas medidas na imagem virada (H - y)
    return H - y1, H - y0


def pipa(d, cx, cy, r):
    d.polygon([(cx, cy - r), (cx + r * 0.7, cy), (cx, cy + r), (cx - r * 0.7, cy)], fill=AMARELO, outline=VERDE2)
    d.line([(cx, cy - r), (cx, cy + r)], fill=VERDE2, width=3); d.line([(cx - r * 0.7, cy), (cx + r * 0.7, cy)], fill=VERDE2, width=3)
    d.line([(cx, cy + r), (cx + r * 0.3, cy + r * 1.5), (cx - r * 0.1, cy + r * 1.9)], fill=VERDE2, width=3)


def texto_cabe(d, txt, caixa, fonte_max, cor):
    x0, y0, x1, y1 = caixa
    for t in range(fonte_max, 8, -1):
        f = ImageFont.truetype(F, t); b = d.textbbox((0, 0), txt, font=f)
        if b[2] - b[0] <= (x1 - x0) and b[3] - b[1] <= (y1 - y0): break
    d.text(((x0 + x1 - (b[2] - b[0])) / 2 - b[0], (y0 + y1 - (b[3] - b[1])) / 2 - b[1]), txt, font=f, fill=cor)


d = ImageDraw.Draw(img)
# painel de baixo (na imagem original: x 58..462, y 895..988)
y0, y1 = caixa_y(895, 988)
d.rectangle([58, y0, 178, y1], fill=BRANCO); pipa(d, 118, (y0 + y1) / 2 - 6, 30)
d.rectangle([179, y0, 462, y1], fill=VERDE)
texto_cabe(d, "LOTÉRICA DA SORTE", (192, y0 + 14, 450, y1 - 14), 40, BRANCO)
# faixas laterais (x 22..92 e 420..490, y 515..870): verde com borda amarela, texto vertical
for (xa, xb), txt in (((22, 92), "LOTÉRICA DA SORTE"), ((420, 490), "JOGUE AQUI")):
    ya, yb = caixa_y(515, 870)
    d.rectangle([xa, ya, xb, yb], fill=VERDE); d.rectangle([xa, ya, xa + 8, yb], fill=AMARELO)
    d.rectangle([xa, yb - 90, xb, yb], fill=BRANCO); pipa(d, (xa + xb) / 2, yb - 52, 22)
    faixa = Image.new("RGB", (yb - 90 - ya - 20, xb - xa - 16), VERDE)
    texto_cabe(ImageDraw.Draw(faixa), txt, (4, 2, faixa.size[0] - 4, faixa.size[1] - 2), 44, BRANCO)
    img.paste(faixa.rotate(90, expand=True), (xa + 12, ya + 10))
# a plaquinha lateral azul junto ao painel (x 466..492, y 895..995)
ya, yb = caixa_y(895, 995)
d.rectangle([466, ya, 492, yb], fill=VERDE)
ImageOps.flip(img).save(sai)
print("ok", sai)
