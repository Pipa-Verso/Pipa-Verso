# Arte própria da regata do conjunto 4 (estampa de letreiro universitário): "REELO" em arco no lugar do letreiro da foto.
# Tela = caixa da estampa no corpo: x -0.090..0.090 m, z 0.975..1.115 m (10 px/mm). Saída PNG com transparência.
import math, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
import numpy as np
F = "D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/fontes/"
OUT = "D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"
W, H = 1800, 1400
def zpx(z): return int(round((1.115 - z) * 10000))

def letra(ch, fonte, cor, contorno, cor_contorno, inline=0, cor_inline=None):
    bb = fonte.getbbox(ch); w = bb[2] - bb[0] + 2 * contorno + 20; h = bb[3] - bb[1] + 2 * contorno + 20
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    o = (contorno + 10 - bb[0], contorno + 10 - bb[1])
    d.text(o, ch, font=fonte, fill=cor_contorno, stroke_width=contorno, stroke_fill=cor_contorno)
    if inline:
        d.text(o, ch, font=fonte, fill=cor_inline, stroke_width=inline, stroke_fill=cor_inline)
    d.text(o, ch, font=fonte, fill=cor)
    return im

def arco(tela, texto, fonte, cy, raio, esp, **kw):
    """Letras em arco para cima, centradas em x=W/2; cy = altura do meio das letras no centro."""
    ims = [letra(c, fonte, **kw) for c in texto]
    larg = [fonte.getlength(c) for c in texto]; tot = sum(larg) + esp * (len(texto) - 1)
    s = -tot / 2
    for im, l in zip(ims, larg):
        meio = s + l / 2; ang = meio / raio
        x = W / 2 + raio * math.sin(ang); y = cy + raio * (1 - math.cos(ang))
        r = im.rotate(-math.degrees(ang), resample=Image.BICUBIC, expand=True)
        tela.alpha_composite(r, (int(x - r.width / 2), int(y - r.height / 2)))
        s += l + esp

def estrela(d, cx, cy, R, cor):
    pts = []
    for k in range(10):
        a = -math.pi / 2 + k * math.pi / 5; r = R if k % 2 == 0 else R * 0.42
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    d.polygon(pts, fill=cor)

def gastar(im, seed=3, forca=0.18):
    """Desgaste leve de silk (pontinhos sem tinta), como estampa de verdade."""
    rng = np.random.default_rng(seed); a = np.array(im).astype(np.float32)
    ruido = rng.random(a.shape[:2])
    from PIL import Image as I
    rb = np.array(I.fromarray((ruido * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2))).astype(np.float32) / 255
    m = (rb > 0.5 + (1 - forca) * 0.08).astype(np.float32) * forca
    a[..., 3] *= (1 - m)
    return I.fromarray(a.astype(np.uint8))

def fazer(nome, face, contorno, inline, pilula_txt, texto_cor, sombra=None):
    t = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(t)
    grande = ImageFont.truetype(F + 'Graduate-Regular.ttf', 455)
    peq = ImageFont.truetype(F + 'Graduate-Regular.ttf', 92)
    # topo pequeno em arco ("REELO WEAR")
    arco(t, 'REELO WEAR', peq, zpx(1.103), 2600, 8, cor=texto_cor, contorno=0, cor_contorno=texto_cor)
    # 3 estrelas (a do meio maior)
    for dx, R in ((-95, 38), (0, 50), (95, 38)): estrela(d, W / 2 + dx, zpx(1.089), R, contorno)
    # REELO em arco, letreiro universitário (contorno grosso + filete de dentro)
    if sombra:
        s = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        arco(s, 'REELO', grande, zpx(1.054) + 30, 1350, 12, cor=sombra, contorno=22, cor_contorno=sombra)
        s = ImageChops.offset(s, 22, 0); t.alpha_composite(s)
    arco(t, 'REELO', grande, zpx(1.054), 1350, 12, cor=face, contorno=22, cor_contorno=contorno, inline=9, cor_inline=inline)
    # pílula com escrita cursiva
    cx, cy = W / 2, zpx(1.019); pw, ph = 500, 96
    d.rounded_rectangle((cx - pw / 2, cy - ph / 2, cx + pw / 2, cy + ph / 2), radius=ph / 2, fill=contorno)
    scr = ImageFont.truetype(F + 'Pacifico-Regular.ttf', 66)
    d.text((cx, cy - 4), pilula_txt, font=scr, fill=inline, anchor='mm')
    # duas linhas de texto pequeno
    ln = ImageFont.truetype(F + 'Oswald.ttf', 64)
    try: ln.set_variation_by_name('Bold')
    except Exception: pass
    d.text((W / 2, zpx(1.0045)), 'SE VOCE GOSTA DE SOLTAR PIPA NA LAJE', font=ln, fill=texto_cor, anchor='mm')
    d.text((W / 2, zpx(0.9965)), 'O CEU DA QUEBRADA E TODO NOSSO', font=ln, fill=texto_cor, anchor='mm')
    t = gastar(t)
    t.save(OUT + nome); print(nome, t.size)

ROSA = (242, 92, 168, 255); PRETO = (21, 21, 21, 255); AZUL = (40, 72, 190, 255); BRANCO = (240, 240, 238, 255)
fazer('A4_regata_preta.png', face=ROSA, contorno=ROSA, inline=PRETO, pilula_txt='solta a pipa', texto_cor=(236, 228, 232, 255))
fazer('A4_regata_branca.png', face=BRANCO, contorno=AZUL, inline=BRANCO, pilula_txt='solta a pipa', texto_cor=(36, 52, 120, 255), sombra=AZUL)
# prévia sobre o fundo do tecido
for n, fundo in (('A4_regata_preta.png', (21, 21, 21)), ('A4_regata_branca.png', (240, 240, 238))):
    im = Image.open(OUT + n); bg = Image.new('RGBA', im.size, fundo + (255,)); bg.alpha_composite(im); bg.convert('RGB').save(sys.argv[1] + '/prev_' + n.replace('.png', '.jpg'))
