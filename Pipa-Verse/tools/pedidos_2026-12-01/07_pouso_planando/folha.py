import sys, glob, os
from PIL import Image, ImageDraw
d = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-01\07_pouso_planando\quadros"
pref, ini, fim, col, saida, passo = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]), sys.argv[5], float(sys.argv[6])
fs = [os.path.join(d, f"{pref}_{i:04d}.jpg") for i in range(ini, fim + 1)]
fs = [f for f in fs if os.path.exists(f)]
w, h = 480, 270
rows = (len(fs) + col - 1) // col
sheet = Image.new("RGB", (w * col, h * rows))
for k, f in enumerate(fs):
    im = Image.open(f).resize((w, h))
    dr = ImageDraw.Draw(im)
    i = int(os.path.basename(f).split("_")[1][:4])
    dr.rectangle([0, 0, 120, 18], fill=(0, 0, 0))
    dr.text((3, 3), f"{os.path.basename(f)} {(i-1)*passo:.2f}s", fill=(255, 255, 0))
    sheet.paste(im, ((k % col) * w, (k // col) * h))
sheet.save(os.path.join(os.path.dirname(d), saida), quality=85)
