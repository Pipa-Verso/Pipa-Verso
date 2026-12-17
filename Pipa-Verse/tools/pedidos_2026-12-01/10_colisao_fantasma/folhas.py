from PIL import Image, ImageDraw
import glob, os
fs = sorted(glob.glob("quadros/q_*.jpg"))
os.makedirs("folhas", exist_ok=True)
n=12
for k in range(0, len(fs), n):
    grp = fs[k:k+n]
    W,H = 480,270
    sheet = Image.new("RGB",(W*3,H*4),"black")
    d = ImageDraw.Draw(sheet)
    for i,f in enumerate(grp):
        im = Image.open(f).resize((W,H))
        x,y = (i%3)*W,(i//3)*H
        sheet.paste(im,(x,y))
        idx=int(f[-8:-4]); d.rectangle([x,y,x+90,y+18],fill="black"); d.text((x+3,y+3),f"q{idx} {(idx-1)/2:.1f}s",fill="yellow")
    sheet.save(f"folhas/f_{k//n:02d}.jpg", quality=85)
