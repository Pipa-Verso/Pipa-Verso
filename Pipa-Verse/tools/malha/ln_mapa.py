import importlib.util, os
from PIL import Image, ImageDraw, ImageFont
spec = importlib.util.spec_from_file_location("ln", r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova\ln_planta.py"); LN = importlib.util.module_from_spec(spec)
try: spec.loader.exec_module(LN)
except Exception: pass
im = Image.new("RGB", (1700, 1100), (120, 140, 90)); d = ImageDraw.Draw(im); O = (80, 40)
P = lambda p: (p[0] + O[0], p[1] + O[1])
f = ImageFont.truetype("arial.ttf", 14)
d.polygon([P(p) for p in LN.NIVEL_ALTO], fill=(190, 170, 140)); d.polygon([P(p) for p in LN.NIVEL_MEDIO], fill=(170, 150, 120))
d.polygon([P(p) for p in LN.LAJE], fill=(150, 120, 100))
for nome, pts, larg, calc, perfil, *_ in LN.RUAS: d.line([P(p) for p in pts], fill=(50, 50, 55), width=int(larg / 0.15))
d.line([P(p) for p in LN.RAMPA], fill=(80, 60, 60), width=40)
for p in LN.PREDIOS:
    cor = {0.0: (230, 120, 90), 6.0: (230, 190, 90), 12.0: (120, 160, 220)}.get(p[5], (200, 200, 200))
    d.rectangle([P((p[1], p[2])), P((p[3], p[4]))], fill=cor, outline=(30, 30, 30)); d.text(P((p[1] + 3, p[2] + 3)), p[0], fill=(0, 0, 0), font=f)
for e in LN.ESCADAS: d.ellipse([P(e[1])[0] - 8, P(e[1])[1] - 8, P(e[1])[0] + 8, P(e[1])[1] + 8], fill=(255, 255, 255))
x0, y0, x1, y1 = LN.PATIO[0][0], LN.PATIO[0][1], LN.PATIO[2][0], LN.PATIO[2][1]; d.rectangle([P((x0, y0)), P((x1, y1))], outline=(255, 0, 255), width=3)
for p in [(888, 421), (1075, 688), (1495, 622), (505, 240)]: d.ellipse([P(p)[0] - 10, P(p)[1] - 10, P(p)[0] + 10, P(p)[1] + 10], outline=(255, 0, 0), width=4)
d.text((10, 10), "Laje Nova (px, 0,15 m/px). azul=alto 12, amarelo=médio 6, laranja=baixo 0; vermelho=pontas soltas; magenta=pátio", fill=(0, 0, 0), font=f)
im.save(r"D:\Pipa Verse\Pipa-Verse\tools\malha\ln_mapa.png")
