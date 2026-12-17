# GG_lado.py antigo.png job.png saida.png x0 y0 x1 y1 [zoom]
# Recorte das duas fotos do jogo (mesmo lugar, mesma câmera) lado a lado ampliado: antigo (Compress da Unity) | job (Burst) | |dif| x8
import sys
from PIL import Image, ImageChops, ImageDraw
a, b, o = sys.argv[1:4]
x0, y0, x1, y1 = map(int, sys.argv[4:8])
z = int(sys.argv[8]) if len(sys.argv) > 8 else 3
A = Image.open(a).convert("RGB").crop((x0, y0, x1, y1))
B = Image.open(b).convert("RGB").crop((x0, y0, x1, y1))
D = ImageChops.difference(A, B).point(lambda v: min(255, v * 8))
w, h = A.size
W, H = w * z, h * z
out = Image.new("RGB", (W * 3 + 16, H + 24), "white")
for i, (im, t) in enumerate([(A, "antigo: Texture2D.Compress"), (B, "novo: job Burst"), (D, "|diferenca| x8")]):
    out.paste(im.resize((W, H), Image.NEAREST), (i * (W + 8), 24))
    ImageDraw.Draw(out).text((i * (W + 8) + 4, 6), t, fill="black")
out.save(o)
px = list(ImageChops.difference(A, B).getdata())
m = sum(sum(p) for p in px) / (3 * len(px))
print(f"{o}: recorte {w}x{h}, diferenca media {m:.2f}/255, max {max(max(p) for p in px)}")
