import sys; from PIL import Image, ImageDraw
exec(open("caixas.py").read())
k = 0
for f, lst in CAIXAS.items():
    im = Image.open("refs/"+f).convert("RGB")
    for nome, x0, y0, x1, y1 in lst:
        c = im.crop((x0, y0, x1, y1)); w, h = c.size; s = 600 / max(w, h)
        c = c.resize((int(w*s), int(h*s)), Image.LANCZOS); d = ImageDraw.Draw(c)
        for i in range(1, 10):
            d.line([(c.width*i/10, 0), (c.width*i/10, c.height)], fill=(0,200,255) if i!=5 else (255,0,0), width=1)
            d.line([(0, c.height*i/10), (c.width, c.height*i/10)], fill=(0,200,255) if i!=5 else (255,0,0), width=1)
            d.text((c.width*i/10+2, 2), str(i), fill=(0,0,0)); d.text((2, c.height*i/10+2), str(10-i), fill=(0,0,0))
        c.save(f"analise/{k:02d}_{nome}.png"); k += 1
print(k)
