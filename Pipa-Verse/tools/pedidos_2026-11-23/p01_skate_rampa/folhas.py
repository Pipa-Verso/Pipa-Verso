# P01 23/11/2026: junta as fotos de cada teste (nome_NN.png) numa folha nome_SEQUENCIA.jpg (4 por linha, com o tempo).
import glob, os, re, sys
from PIL import Image, ImageDraw
D = r"D:\Pipa Verse\Pipa-Verse\production\qa\evidence\pedidos_2026-11-23\p01_skate_rampa"
pref = sys.argv[1] if len(sys.argv) > 1 else ""
grupos = {}
for f in glob.glob(os.path.join(D, pref + "*_[0-9][0-9].png")):
    m = re.match(r"(.*)_(\d\d)\.png$", os.path.basename(f))
    grupos.setdefault(m.group(1), []).append((int(m.group(2)), f))
for nome, fs in grupos.items():
    fs.sort(); ims = [Image.open(f).convert("RGB") for _, f in fs]
    w = 480; h = int(ims[0].height * w / ims[0].width); col = 4; lin = (len(ims) + col - 1) // col
    folha = Image.new("RGB", (w * col, h * lin), "black"); d = ImageDraw.Draw(folha)
    for i, im in enumerate(ims):
        x, y = (i % col) * w, (i // col) * h
        folha.paste(im.resize((w, h)), (x, y)); d.text((x + 8, y + 6), f"{nome}  {i * 0.25:.2f} s", fill=(255, 255, 0))
    folha.save(os.path.join(D, nome + "_SEQUENCIA.jpg"), quality=85)
    print(nome, len(ims))
