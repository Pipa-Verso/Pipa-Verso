import os
from PIL import Image
d = os.path.join(os.path.dirname(os.path.abspath(__file__)), "quadros")
fs = sorted(f for f in os.listdir(d) if f.startswith("q_"))
for k in range(0, len(fs), 6):
    grp = fs[k:k+6]
    ims = [Image.open(os.path.join(d, f)) for f in grp]
    w, h = ims[0].size
    sheet = Image.new("RGB", (w*2, h*3))
    for i, im in enumerate(ims):
        sheet.paste(im, ((i % 2)*w, (i//2)*h))
    sheet.save(os.path.join(d, "folha_%02d.jpg" % (k//6)), quality=80)
print("ok")
