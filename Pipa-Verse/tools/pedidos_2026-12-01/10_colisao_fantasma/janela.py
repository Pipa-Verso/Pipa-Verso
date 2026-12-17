# Folha de quadros (6 por segundo) de uma janela do vídeo, recorte central.
import subprocess, imageio_ffmpeg, sys, os
from PIL import Image, ImageDraw
ff = imageio_ffmpeg.get_ffmpeg_exe(); t0, t1, nome = float(sys.argv[1]), float(sys.argv[2]), sys.argv[3]
os.makedirs("janelas", exist_ok=True)
subprocess.run([ff, "-y", "-loglevel", "error", "-ss", str(t0), "-to", str(t1), "-i", r"C:\Users\Usuário\Desktop\Colisão fantasma.mp4", "-vf", "fps=6,crop=1200:700:360:250,scale=480:280", r"janelas\tmp_%03d.png"], check=True)
fs = sorted(f for f in os.listdir("janelas") if f.startswith("tmp_"))
cols = 4; rows = (len(fs)+cols-1)//cols
S = Image.new("RGB", (480*cols, 280*rows))
d = ImageDraw.Draw(S)
for i, f in enumerate(fs):
    im = Image.open(os.path.join("janelas", f)); x, y = (i%cols)*480, (i//cols)*280; S.paste(im, (x, y))
    d.rectangle([x, y, x+70, y+16], fill="black"); d.text((x+3, y+2), "%.2fs" % (t0 + i/6), fill="yellow")
for f in fs: os.remove(os.path.join("janelas", f))
S.save(os.path.join("janelas", nome + ".jpg"), quality=85)
