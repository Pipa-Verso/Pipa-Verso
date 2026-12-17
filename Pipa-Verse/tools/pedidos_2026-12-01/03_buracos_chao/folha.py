from PIL import Image
import glob
fs = sorted(glob.glob(r"quadros\q_*.jpg"))
for k in range(0, len(fs), 12):
    grp = fs[k:k+12]
    W, H = 480, 270
    sheet = Image.new("RGB", (W*3, H*4), "black")
    for i, f in enumerate(grp):
        im = Image.open(f).resize((W, H))
        sheet.paste(im, ((i%3)*W, (i//3)*H))
    sheet.save(f"folha_{k//12+1}.jpg", quality=85)
    print(f"folha_{k//12+1}", grp[0], grp[-1])
