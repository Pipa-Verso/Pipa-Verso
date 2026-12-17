import subprocess, os, imageio_ffmpeg
from PIL import Image
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Npc sem animação.mp4"
here = os.path.dirname(os.path.abspath(__file__))
outd = os.path.join(here, "zoom")
os.makedirs(outd, exist_ok=True)
# tempo, (x0,y0,x1,y1) em fracao da tela
alvos = [(4.0,(0.25,0.35,0.5,0.85)),(5.5,(0.25,0.35,0.5,0.85)),(7.5,(0.25,0.4,0.5,0.9)),(9.0,(0.2,0.4,0.45,0.85)),
         (10.0,(0.15,0.35,0.45,0.85)),(11.0,(0.15,0.35,0.45,0.85)),(12.0,(0.15,0.4,0.45,0.85)),(13.0,(0.1,0.4,0.4,0.85))]
for t, box in alvos:
    p = os.path.join(outd, "t%04.1f.png" % t)
    subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-y", "-ss", str(t), "-i", src, "-frames:v", "1", p], check=True)
    im = Image.open(p); W, H = im.size
    c = im.crop((int(box[0]*W), int(box[1]*H), int(box[2]*W), int(box[3]*H)))
    c.save(p.replace(".png", "_crop.jpg"), quality=88); os.remove(p)
print("ok", W, H)
