# Artes do conjunto 5: xadrez do top (tileável, repetição 8 cm) e o texto próprio do peito (branco, serifado).
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = "D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"
AZ = (170, 192, 212); BR = (238, 240, 240); VM = (178, 40, 52); VM2 = (150, 28, 40); TL = (126, 162, 168); NV = (60, 74, 104)
# faixas (cor, mm) — medidas no close 5/7: fundo azul-acinzentado claro, faixa vermelha larga, filetes brancos e vermelhos
SETT = [(AZ, 5.0), (BR, 1.2), (AZ, 2.5), (VM, 7.0), (AZ, 1.6), (VM2, 1.2), (AZ, 5.5), (TL, 2.4), (AZ, 2.0), (BR, 1.0),
        (AZ, 6.0), (VM, 1.4), (AZ, 3.0), (NV, 0.7), (AZ, 4.0), (BR, 2.2), (AZ, 3.0), (VM, 3.0), (AZ, 4.5), (TL, 1.6)]
tot = sum(m for _, m in SETT); N = 1024
fio = np.zeros((N, 3))
x = 0.0
for cor, mm in SETT:
    a = int(round(x / tot * N)); x += mm; b = int(round(x / tot * N)); fio[a:b] = cor
urd = fio[None, :, :].repeat(N, 0); trama = fio[:, None, :].repeat(N, 1)
# sarja 2x2: em cada ponto aparece a urdidura ou a trama, em diagonal
ii, jj = np.mgrid[0:N, 0:N]
sarja = (((ii + jj) // 3) % 2).astype(np.float32)[..., None]
img = urd * sarja + trama * (1 - sarja)
img = 0.55 * img + 0.45 * (urd + trama) / 2                       # mistura (o olho não vê o fio a 12 px/mm)
rng = np.random.default_rng(5); img *= (0.96 + 0.08 * rng.random((N, N, 1)))
Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)).save(OUT + 'A5_xadrez.png')
print('xadrez', tot, 'mm de repetição')
# texto do peito: 2 linhas brancas serifadas (Cambria negrito), tela 0.150 x 0.040 m (10 px/mm)
W, H = 1500, 400
t = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(t)
f1 = ImageFont.truetype('C:/Windows/Fonts/cambriab.ttf', 150)
d.text((W / 2, 110), 'VOA ALTO NA LAJE', font=f1, fill=(246, 246, 244, 255), anchor='mm')
d.text((W / 2, 285), 'REELO WEAR', font=f1, fill=(246, 246, 244, 255), anchor='mm')
a = np.array(t).astype(np.float32); m = rng.random(a.shape[:2]) < 0.06; a[..., 3][m] *= 0.5
Image.fromarray(a.astype(np.uint8)).save(OUT + 'A5_top_texto.png')
bg = Image.open(OUT + 'A5_xadrez.png').convert('RGBA').resize((W, H)); bg.alpha_composite(Image.open(OUT + 'A5_top_texto.png'))
bg.convert('RGB').save(sys.argv[1] + '/prev_A5.jpg')
# folha de sublimação do top: caixa x -0.15..0.15, z 0.93..1.10 (10 px/mm), xadrez em escala real + texto no peito
X0, X1, Z0, Z1 = -0.15, 0.15, 0.93, 1.10
WW, HH = int((X1 - X0) * 10000), int((Z1 - Z0) * 10000)
rep = int(round(tot * 10))
tile = Image.open(OUT + 'A5_xadrez.png').resize((rep, rep), Image.LANCZOS)
folha = Image.new('RGB', (WW, HH))
for yy in range(0, HH, rep):
    for xx in range(-rep // 2, WW, rep): folha.paste(tile, (xx, yy))
folha = folha.convert('RGBA')
txt = Image.open(OUT + 'A5_top_texto.png'); tw = int(0.112 * 10000); th = int(tw * txt.height / txt.width)
txt = txt.resize((tw, th), Image.LANCZOS)
zc = 1.035; folha.alpha_composite(txt, (WW // 2 - tw // 2, int((Z1 - zc) * 10000) - th // 2))
folha.convert('RGB').save(OUT + 'A5_top_sublim.png'); print('folha', WW, HH)
# lenço: xadrez búfalo vermelho/preto (repetição 2,4 cm), folha da caixa x -0.13..0.13, z 1.20..1.52
R_, P_ = np.array([176, 22, 34.]), np.array([22, 18, 20.])
rep = 240; W2, H2 = 2600, 3200
ii, jj = np.mgrid[0:H2, 0:W2]
a = ((jj % rep) < rep / 2); b = ((ii % rep) < rep / 2)
cor = np.where((a & b)[..., None], P_, np.where((a ^ b)[..., None], (R_ * 0.55 + P_ * 0.45), R_))
sar = (((ii + jj) // 4) % 2)[..., None]; cor = cor * (0.93 + 0.07 * sar)
Image.fromarray(np.clip(cor, 0, 255).astype(np.uint8)).save(OUT + 'A5_lenco_xadrez.png'); print('lenco ok')
folha2 = Image.new('RGB', (WW, HH))
rep = int(round(tot * 10)); tile = Image.open(OUT + 'A5_xadrez.png').resize((rep, rep), Image.LANCZOS)
for yy in range(0, HH, rep):
    for xx in range(-rep // 2, WW, rep): folha2.paste(tile, (xx, yy))
folha2.save(OUT + 'A5_top_sublim_costas.png'); print('costas ok')
