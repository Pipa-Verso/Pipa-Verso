# o12h 13/11/2026: imagens lado a lado ANTIGO (LOD0 original) x NOVO (low poly), de perto e a 8 m, com triângulos,
# e a FOLHA_arbustos.jpg com as 5 plantas. Entrada/saída: fotos_lowpoly/.
import os, sys, json
from PIL import Image, ImageDraw, ImageFont

D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fotos_lowpoly')
TRI_NOVO = json.loads(sys.argv[1]) if len(sys.argv) > 1 else {}
TRI_ANT = {"Arbusto_A": (100992, 9546), "Arbusto_B": (126048, 11988), "Vinca_vermelha": (111818, 12980),
           "Vinca_rosa": (112450, 13066), "Vinca_branca": (116554, 13572)}
try:
    F = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 22); F2 = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 30)
except Exception:
    F = F2 = ImageFont.load_default()


def mil(n):
    return f'{n:,}'.replace(',', '.')


def rot(img, txt, cor):
    d = ImageDraw.Draw(img); bb = d.textbbox((10, 10), txt, font=F)
    d.rectangle((bb[0] - 6, bb[1] - 4, bb[2] + 6, bb[3] + 4), fill=(0, 0, 0)); d.text((10, 10), txt, fill=cor, font=F)


W, H = 560, 420
linhas = []
for p, (t0, t2) in TRI_ANT.items():
    tn = TRI_NOVO.get(p, 0)
    quad = Image.new('RGB', (W * 2, H * 2), (30, 30, 30))
    for j, dist in enumerate(('perto', '8m')):
        a = Image.open(os.path.join(D, f'{p}_{dist}_orig.png')).convert('RGB')
        b = Image.open(os.path.join(D, f'{p}_{dist}_lowpoly.png')).convert('RGB')
        if dist == '8m':   # recorta em volta da planta (mesmo recorte nos dois)
            a = a.crop((200, 150, 600, 450)); b = b.crop((200, 150, 600, 450))
        a = a.resize((W, H)); b = b.resize((W, H))
        rot(a, f'ANTIGO {"de perto" if dist == "perto" else "a 8 m"} - LOD0 {mil(t0)} tri (no jogo hoje: LOD2 {mil(t2)})', (255, 210, 120))
        rot(b, f'NOVO {"de perto" if dist == "perto" else "a 8 m"} - low poly {mil(tn)} tri', (140, 255, 160))
        quad.paste(a, (0, j * H)); quad.paste(b, (W, j * H))
    quad.save(os.path.join(D, f'{p}_antigo_x_novo.jpg'), quality=90)
    linhas.append((p, quad))

# folha: as 5 plantas, cada uma numa linha (antigo/novo de perto e a 8 m), com título
tw, th = W // 2, H // 2
folha = Image.new('RGB', (tw * 4, 60 + th * len(linhas)), (24, 24, 24))
d = ImageDraw.Draw(folha)
d.text((12, 14), 'Arbustos e vincas - antigo (esquerda de cada par) x low poly novo (direita). De perto e a 8 m.', fill=(255, 255, 255), font=F2)
for i, (p, q) in enumerate(linhas):
    pa = q.crop((0, 0, W, H)).resize((tw, th)); pb = q.crop((W, 0, 2 * W, H)).resize((tw, th))
    la = q.crop((0, H, W, 2 * H)).resize((tw, th)); lb = q.crop((W, H, 2 * W, 2 * H)).resize((tw, th))
    y = 60 + i * th
    for k, im in enumerate((pa, pb, la, lb)): folha.paste(im, (k * tw, y))
    d.text((8, y + th - 30), f'{p}: {mil(TRI_ANT[p][0])} -> {mil(TRI_NOVO.get(p, 0))} tri', fill=(255, 255, 0), font=F)
folha.save(os.path.join(D, 'FOLHA_arbustos.jpg'), quality=90)
print('ok', [p for p, _ in linhas])
