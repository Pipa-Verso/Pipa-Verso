# Tira de quadros 60 fps seguidos, recorte em resolução cheia. uso: python tira.py t0 x0 y0 x1 y1 n nome
import subprocess, imageio_ffmpeg, os, sys
import numpy as np
from PIL import Image
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Vidros dos prédios tremendo.mp4"
aqui = os.path.dirname(os.path.abspath(__file__))
t0, x0, y0, x1, y1, n = float(sys.argv[1]), *map(int, sys.argv[2:7]); nome = sys.argv[7]
raw = subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-ss", str(t0), "-i", src, "-frames:v", str(n), "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], capture_output=True, check=True).stdout
f = np.frombuffer(raw, np.uint8).reshape(-1, 1080, 1920, 3)[:, y0:y1, x0:x1]
cols = 2
rows = (len(f) + cols - 1) // cols
h, w = f.shape[1:3]
out = np.zeros((rows * (h + 4), cols * (w + 4), 3), np.uint8) + 255
for i, q in enumerate(f):
    r, c = divmod(i, cols); out[r*(h+4):r*(h+4)+h, c*(w+4):c*(w+4)+w] = q
os.makedirs(os.path.join(aqui, "cintilar"), exist_ok=True)
Image.fromarray(out).save(os.path.join(aqui, "cintilar", nome + ".png"))
# brilho médio de cada quadro no recorte
print([round(float(q.mean()), 1) for q in f])
