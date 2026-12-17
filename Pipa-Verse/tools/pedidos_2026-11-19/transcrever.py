import os, subprocess, numpy as np, imageio_ffmpeg
from faster_whisper import WhisperModel
FF = imageio_ffmpeg.get_ffmpeg_exe()
OUT = r"D:\Pipa Verse\Pipa-Verse\production\pedidos-2026-11-19"
D = os.path.join(os.path.expanduser("~"), "Desktop")
alvo = [("t16_arvores_longe","Arvores"),("t17_zoom_manobras","Zoom nas manobras"),("t18_vidros_predios","Textura dos vidros dos prédios bugada"),
        ("t19_shift_skate","Shitf no skate"),("t20_som_skate","Skate sem som"),("t21_lutas","Lutas erradas")]
m = WhisperModel("medium", device="cpu", compute_type="int8", cpu_threads=12)
for slug, nome in alvo:
    v = os.path.join(D, nome + ".mp4"); d = os.path.join(OUT, slug); os.makedirs(os.path.join(d,"quadros"), exist_ok=True)
    subprocess.run([FF,"-y","-loglevel","error","-i",v,"-vf","fps=2,scale=960:-2","-q:v","4",os.path.join(d,"quadros","q_%04d.jpg")])
    raw = subprocess.run([FF,"-loglevel","error","-i",v,"-f","f32le","-ac","1","-ar","16000","-"],capture_output=True).stdout
    segs, info = m.transcribe(np.frombuffer(raw, np.float32), language="pt", beam_size=5)
    linhas = [f"[{s.start:6.1f}s - {s.end:6.1f}s] {s.text.strip()}" for s in segs]
    open(os.path.join(d,"fala.txt"),"w",encoding="utf-8").write(f"Vídeo: {v}\nDuração: {info.duration:.1f}s\nQuadros: quadros/q_NNNN.jpg = 2 por segundo (tempo = (N-1)/2 s)\n\n" + "\n".join(linhas) + "\n")
    print(slug, f"{info.duration:.0f}s", len(linhas), flush=True)
print("FIM")
