# junta várias fotos numa folha (com o nome de cada uma) para conferência rápida
import sys, glob, os
from PIL import Image, ImageDraw
pasta, saida = sys.argv[1], sys.argv[2]; padrao = sys.argv[3] if len(sys.argv) > 3 else "*.png"; col = int(sys.argv[4]) if len(sys.argv) > 4 else 5
arqs = sorted(glob.glob(os.path.join(pasta, padrao)))
lado = int(sys.argv[5]) if len(sys.argv) > 5 else 300
ims = []
for a in arqs:
    im = Image.open(a).convert("RGB"); im.thumbnail((lado, lado)); ims.append((os.path.basename(a)[:-4], im))
lin = (len(ims) + col - 1) // col
folha = Image.new("RGB", (col * lado, lin * (lado + 16)), (30, 30, 30)); d = ImageDraw.Draw(folha)
for i, (n, im) in enumerate(ims):
    x, y = (i % col) * lado, (i // col) * (lado + 16); folha.paste(im, (x, y + 16)); d.text((x + 3, y + 2), n, fill=(255, 255, 0))
folha.save(saida); print(saida, len(ims))
