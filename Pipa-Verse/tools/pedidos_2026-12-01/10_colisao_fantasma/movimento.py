# Mede o quanto a cena se move entre quadros (10 por segundo): parada brusca = batida.
import subprocess, imageio_ffmpeg, numpy as np
ff = imageio_ffmpeg.get_ffmpeg_exe(); W, H = 192, 108
p = subprocess.Popen([ff, "-loglevel", "error", "-i", r"C:\Users\Usuário\Desktop\Colisão fantasma.mp4", "-vf", "fps=10,scale=%d:%d,format=gray" % (W, H), "-f", "rawvideo", "-"], stdout=subprocess.PIPE)
prev = None; out = []; i = 0
while True:
    b = p.stdout.read(W*H)
    if len(b) < W*H: break
    f = np.frombuffer(b, np.uint8).reshape(H, W).astype(np.float32)
    reg = f[15:70, 30:150]   # meio da cena, sem HUD
    if prev is not None: out.append((i/10, float(np.abs(reg - prev).mean())))
    prev = reg; i += 1
with open("movimento.txt", "w") as h:
    for t, d in out: h.write("%5.1f %6.2f %s\n" % (t, d, "#" * int(d)))
