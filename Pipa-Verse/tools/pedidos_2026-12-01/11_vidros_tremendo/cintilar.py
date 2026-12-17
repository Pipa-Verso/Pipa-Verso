# Mapa de cintilação: |f(t) - (f(t-1)+f(t+1))/2| em quadros 60 fps seguidos (z-fighting pisca quadro a quadro; movimento suave quase some).
import subprocess, imageio_ffmpeg, os, sys
import numpy as np
from PIL import Image
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Vidros dos prédios tremendo.mp4"
aqui = os.path.dirname(os.path.abspath(__file__))
W, H = 1920, 1080
def ler(t0, n):
    cmd = [ff, "-hide_banner", "-loglevel", "error", "-ss", str(t0), "-i", src, "-frames:v", str(n), "-f", "rawvideo", "-pix_fmt", "gray", "-"]
    raw = subprocess.run(cmd, capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, H, W).astype(np.float32)
saida = os.path.join(aqui, "cintilar"); os.makedirs(saida, exist_ok=True)
for t0 in [float(x) for x in sys.argv[1:]]:
    f = ler(t0, 30)
    flick = np.abs(f[1:-1] - 0.5 * (f[:-2] + f[2:]))
    m = np.percentile(flick, 90, axis=0)  # pisca repetido, não um salto só
    img = np.clip(m * 8, 0, 255).astype(np.uint8)
    Image.fromarray(img).resize((960, 540)).save(os.path.join(saida, f"mapa_{t0:.1f}.png"))
    # 4 quadros seguidos inteiros para olhar
    for i in range(4):
        Image.fromarray(f[10 + i].astype(np.uint8)).save(os.path.join(saida, f"f_{t0:.1f}_{i}.png"))
    print(t0, "media", m.mean().round(2))
