# Extrai 1 quadro/s, folha-resumo e fala (faster_whisper) do vídeo do pedido T10.
import cv2, os, sys, numpy as np, subprocess
VID = r"C:\Users\Usuário\Desktop\Guarda roupa.mp4"
OUT = r"D:\Pipa Verse\Pipa-Verse\production\pedidos-2026-11-18b\t10_guarda_roupa"
os.makedirs(OUT + r"\quadros", exist_ok=True)
cap = cv2.VideoCapture(VID); fps = cap.get(cv2.CAP_PROP_FPS); n = int(cap.get(cv2.CAP_PROP_FRAME_COUNT))
dur = n / fps; print("fps", fps, "quadros", n, "dur", dur)
thumbs = []
for s in range(int(dur) + 1):
    cap.set(cv2.CAP_PROP_POS_MSEC, s * 1000); ok, f = cap.read()
    if not ok: continue
    cv2.imencode('.jpg', f)[1].tofile(OUT + r"\quadros\q%03d.jpg" % s)
    t = cv2.resize(f, (384, int(384 * f.shape[0] / f.shape[1])))
    cv2.putText(t, "%ds" % s, (6, 24), cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 255, 255), 2)
    thumbs.append(t)
cols = 6
while len(thumbs) % cols: thumbs.append(np.zeros_like(thumbs[0]))
rows = [np.hstack(thumbs[i:i + cols]) for i in range(0, len(thumbs), cols)]
cv2.imencode('.jpg', np.vstack(rows))[1].tofile(OUT + r"\folha.jpg")
import imageio_ffmpeg
ff = imageio_ffmpeg.get_ffmpeg_exe()
raw = subprocess.run([ff, "-i", VID, "-f", "s16le", "-ac", "1", "-ar", "16000", "-"], capture_output=True).stdout
audio = np.frombuffer(raw, np.int16).astype(np.float32) / 32768.0
from faster_whisper import WhisperModel
m = WhisperModel("medium", device="cpu", compute_type="int8")
segs, _ = m.transcribe(audio, language="pt")
with open(OUT + r"\fala.txt", "w", encoding="utf-8") as fo:
    for sg in segs:
        l = "[%6.1f-%6.1f] %s" % (sg.start, sg.end, sg.text.strip()); print(l); fo.write(l + "\n")
