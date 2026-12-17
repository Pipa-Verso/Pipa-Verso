# monta uma folha de contato com a textura base (x cor) dos materiais pedidos -> png
import re, io, os, sys
from PIL import Image, ImageDraw
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
TEXD = os.path.join(A, "TexturasGlb")
g2 = {}
for f in os.listdir(TEXD):
    if f.endswith(".png.meta"):
        g2[re.search(r"guid: (\w{32})", io.open(os.path.join(TEXD, f), encoding="utf-8").read()).group(1)] = os.path.join(TEXD, f[:-5])
saida = sys.argv[1]; mats = sys.argv[2:]
W = 160; folha = Image.new("RGB", (W * 6, (W + 30) * ((len(mats) + 5) // 6)), (40, 40, 40)); d = ImageDraw.Draw(folha)
for i, rel in enumerate(mats):
    t = io.open(os.path.join(A, "Cenario", rel), encoding="utf-8").read()
    c = re.search(r"baseColorFactor: \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+)", t); c = tuple(float(x) for x in c.groups()) if c else (1, 1, 1)
    m = re.search(r"baseColorTexture:\n\s*m_Texture: \{fileID: 28\d+, guid: (\w{32})", t)
    if m and m.group(1) in g2: im = Image.open(g2[m.group(1)]).convert("RGB").resize((W, W))
    else: im = Image.new("RGB", (W, W), (255, 255, 255))
    im = Image.merge("RGB", [ch.point(lambda v, k=k: int(v * k)) for ch, k in zip(im.split(), c)])
    x, y = (i % 6) * W, (i // 6) * (W + 30); folha.paste(im, (x, y)); d.text((x + 2, y + W + 2), os.path.basename(rel)[:26], fill=(255, 255, 0))
folha.save(saida)
