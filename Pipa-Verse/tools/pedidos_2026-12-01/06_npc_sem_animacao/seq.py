import subprocess, os, sys, imageio_ffmpeg
from PIL import Image
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Npc sem animação.mp4"
here = os.path.dirname(os.path.abspath(__file__))
t0, dur, nome = float(sys.argv[1]), float(sys.argv[2]), sys.argv[3]
x0, y0, x1, y1 = [float(v) for v in sys.argv[4:8]]
tmp = os.path.join(here, "zoom", "tmp_%03d.png")
subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-y", "-ss", str(t0), "-t", str(dur), "-i", src,
                "-vf", "fps=4,crop=iw*%f:ih*%f:iw*%f:ih*%f,scale=-2:360" % (x1-x0, y1-y0, x0, y0), tmp], check=True)
fs = sorted(f for f in os.listdir(os.path.join(here, "zoom")) if f.startswith("tmp_"))
ims = [Image.open(os.path.join(here, "zoom", f)) for f in fs]
w, h = ims[0].size; cols = 4; rows = (len(ims)+cols-1)//cols
sheet = Image.new("RGB", (w*cols, h*rows))
for i, im in enumerate(ims):
    sheet.paste(im, ((i % cols)*w, (i//cols)*h))
sheet.save(os.path.join(here, "zoom", nome + ".jpg"), quality=85)
for f in fs:
    os.remove(os.path.join(here, "zoom", f))
print(len(ims), w, h)
