# o12h: monta uma imagem por tomada, ANTES em cima e DEPOIS embaixo, com rótulo e números (triângulos da floresta/plantas e da tela).
# uso: python montar.py <pasta_fotos> <pasta_saida>
import sys, os, re
from PIL import Image, ImageDraw, ImageFont

src, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
med = {}
for pasta in (src,):
    f = os.path.join(pasta, 'medidas.txt')
    if os.path.exists(f):
        for l in open(f, encoding='utf-8'):
            m = re.match(r'(\S+)_(antes|depois) ', l)
            if m:
                med[(m.group(1), m.group(2))] = l
try:
    fonte = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 26)
except Exception:
    fonte = ImageFont.load_default()


def M(chave, rx):
    l = med.get(chave, '')
    m = re.search(rx, l)
    return m.group(1) if m else '?'


def mi(v):
    try:
        return f'{int(v) / 1e6:.2f} M'.replace('.', ',')
    except Exception:
        return v


nomes = sorted({k[0] for k in med} | {re.sub(r'_(antes|depois)\.png$', '', f) for f in os.listdir(src) if f.endswith('.png')})
for n in nomes:
    pa, pd = os.path.join(src, n + '_antes.png'), os.path.join(src, n + '_depois.png')
    if not (os.path.exists(pa) and os.path.exists(pd)):
        continue
    a, d = Image.open(pa).convert('RGB'), Image.open(pd).convert('RGB')
    w, h = a.size
    img = Image.new('RGB', (w, h * 2 + 8), (20, 20, 20))
    img.paste(a, (0, 0)); img.paste(d, (0, h + 8))
    dr = ImageDraw.Draw(img)
    for i, tag in enumerate(('antes', 'depois')):
        k = (n, tag)
        txt = (f'{"ANTES" if tag == "antes" else "DEPOIS"} - {n} | tela {mi(M(k, r"UnityStats tris=(\d+)"))} tri | '
               f'arvores {mi(M(k, r"floresta tris=(\d+)"))} (cheias {M(k, r"cheias=(\d+)")}, decimadas {M(k, r"decimadas=(\d+)")}, cartoes {M(k, r"cartoes=(\d+)")}) | '
               f'plantas {mi(M(k, r"plantas tris=(\d+)"))}')
        y = i * (h + 8) + h - 44
        bb = dr.textbbox((12, y), txt, font=fonte)
        dr.rectangle((bb[0] - 8, bb[1] - 6, bb[2] + 8, bb[3] + 6), fill=(0, 0, 0))
        dr.text((12, y), txt, fill=(255, 210, 120) if tag == 'antes' else (140, 255, 160), font=fonte)
    img.save(os.path.join(out, n + '_antes_depois.jpg'), quality=88)
    print('ok', n)
