# Extrai quadros (1 por segundo) e transcreve a fala (pt) de cada vídeo do Desktop.
import os, subprocess, sys, glob, unicodedata, re
import imageio_ffmpeg
from faster_whisper import WhisperModel
FF = imageio_ffmpeg.get_ffmpeg_exe()
OUT = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-02\videos"
vids = sorted(glob.glob(os.path.join(os.path.expanduser("~"), "Desktop", "*.mp4")))
alvo = ["Animação do skate na rampa bugada","Obstaculos invisiveis","Roupas","180 no skate","Bug na manobra do skate"]
def slug(s):
    s = unicodedata.normalize("NFKD", s).encode("ascii","ignore").decode().lower()
    return re.sub(r"[^a-z0-9]+","_",s).strip("_")
try:
    m = WhisperModel("medium", device="cpu", compute_type="int8", cpu_threads=12)
except Exception as e:
    print("cuda falhou", e); m = WhisperModel("medium", device="cpu", compute_type="int8")
for v in vids:
    nome = os.path.splitext(os.path.basename(v))[0]
    if unicodedata.normalize("NFC",nome) not in [unicodedata.normalize("NFC",a) for a in alvo] or os.path.isdir(os.path.join(OUT, slug(nome))): continue
    d = os.path.join(OUT, slug(nome)); os.makedirs(os.path.join(d,"quadros"), exist_ok=True)
    subprocess.run([FF,"-y","-loglevel","error","-i",v,"-vf","fps=4,scale=960:-2","-q:v","4",os.path.join(d,"quadros","q_%04d.jpg")])
    import numpy as np
    raw = subprocess.run([FF,"-loglevel","error","-i",v,"-f","f32le","-ac","1","-ar","16000","-"],capture_output=True).stdout
    audio = np.frombuffer(raw, np.float32)
    segs, info = m.transcribe(audio, language="pt", vad_filter=False, beam_size=5)
    linhas = [f"[{s.start:6.1f}s - {s.end:6.1f}s] {s.text.strip()}" for s in segs]
    open(os.path.join(d,"transcricao.txt"),"w",encoding="utf-8").write(f"Vídeo: {v}\nDuração: {info.duration:.1f}s\nQuadros: quadros/q_NNNN.jpg = 4 por segundo (tempo = (N-1)/4 s)\n\n" + "\n".join(linhas) + "\n")
    print(nome, "->", d, f"{info.duration:.0f}s", len(linhas), "falas", flush=True)
print("FIM")
