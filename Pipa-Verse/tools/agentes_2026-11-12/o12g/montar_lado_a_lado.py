# O12G — monta as fotos LADO_A_LADO (original × low poly, com triângulos) de cada prédio e uma folha por tipo.
import json, os, glob
from PIL import Image, ImageDraw, ImageFont
B = os.path.dirname(os.path.abspath(__file__)); F = os.path.join(B, 'fotos')
P = json.load(open(os.path.join(B, 'predios_params.json'), encoding='utf-8'))
try:
    fnt = ImageFont.truetype('arial.ttf', 30); fp = ImageFont.truetype('arial.ttf', 22)
except Exception:
    fnt = fp = ImageFont.load_default()
pt = lambda n: f'{n:,}'.replace(',', '.')
por_tipo = {}
for nome, p in P.items():
    base = os.path.join(F, f"tipo{p['tipo']}_{nome}_0")
    if not os.path.exists(base + '_original.png'):
        continue
    a = Image.open(base + '_original.png').convert('RGB'); b = Image.open(base + '_lowpoly.png').convert('RGB')
    c = Image.new('RGB', (a.width * 2 + 8, a.height + 50), (255, 255, 255)); c.paste(a, (0, 50)); c.paste(b, (a.width + 8, 50))
    d = ImageDraw.Draw(c)
    d.rectangle((0, 0, c.width, 46), fill=(30, 30, 30))
    d.text((10, 10), f"{nome}  |  tipo {p['tipo']}  |  {p['W']:.1f} × {p['D']:.1f} × {p['H']:.1f} m".replace('.', ','), fill=(255, 255, 255), font=fp)
    for x, txt in ((10, f"ORIGINAL  {pt(p['tri_original'])} tri"), (a.width + 18, f"LOW POLY  {pt(p['tri_lowpoly'])} tri")):
        d.rectangle((x - 6, 56, x + 430, 98), fill=(0, 0, 0)); d.text((x, 60), txt, fill=(255, 255, 255), font=fnt)
    out = os.path.join(F, f"LADO_A_LADO_tipo{p['tipo']}_{nome}.png"); c.save(out)
    por_tipo.setdefault(p['tipo'], []).append(out)
# folha por tipo (miniaturas de todos os pares do tipo)
for tp, arqs in sorted(por_tipo.items()):
    th = [Image.open(x).resize((800, 275)) for x in arqs]
    cols = 2; rows = (len(th) + 1) // 2
    folha = Image.new('RGB', (cols * 808, rows * 283), (255, 255, 255))
    for i, im in enumerate(th): folha.paste(im, ((i % cols) * 808, (i // cols) * 283))
    folha.save(os.path.join(F, f'FOLHA_tipo{tp}.jpg'), quality=85)
print({k: len(v) for k, v in por_tipo.items()})
