# monta fotos/folha_<clipe>.png: cada linha = um quadro, ANTES | DEPOIS, linha vermelha = chão z 0 (abaixo dela = dentro do chão)
import json, os
from PIL import Image, ImageDraw, ImageFont
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fotos') + os.sep
med = json.load(open(P + 'folha_medidas.json'))
F = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 15); FB = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 20)
S = 0.62
por = {}
for n, f, tag, l, r, c, m in med: por.setdefault(n, {}).setdefault(f, {})[tag] = (l, r, c, m)
for n, quadros in por.items():
    w = int(760 * S); h = int(520 * S); top = 40; lab = 40
    folha = Image.new('RGB', (2 * w + 30, top + len(quadros) * (h + lab + 10)), (245, 245, 245))
    d = ImageDraw.Draw(folha)
    d.text((10, 8), f"{n}: ANTES × DEPOIS (_CHAO1611) — linha vermelha = chão", font=FB, fill=(20, 20, 20))
    y = top
    for f in sorted(quadros):
        for j, tag in enumerate(('A', 'D')):
            im = Image.open(P + f"{n}_{f:03d}_{tag}.png").convert('RGB').resize((w, h))
            di = ImageDraw.Draw(im); di.line([(0, h // 2), (w, h // 2)], fill=(230, 30, 30), width=2)
            x = 10 + j * (w + 10); folha.paste(im, (x, y + lab))
            l, r, c, m = quadros[f][tag]
            txt = f"q{f} {'ANTES' if tag == 'A' else 'DEPOIS'}: tênis E {l:+.1f} / D {r:+.1f} mm; corpo {c:+.0f}; mão {m:+.0f} mm"
            d.text((x, y + 12), txt, font=F, fill=(160, 20, 20) if min(l, r, c, m) < -1 else (20, 110, 40))
        y += h + lab + 10
    folha.save(P + f"folha_{n}.png")
    print(P + f"folha_{n}.png", folha.size)
