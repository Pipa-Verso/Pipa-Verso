import os, subprocess, numpy as np, imageio_ffmpeg
from faster_whisper import WhisperModel
FF = imageio_ffmpeg.get_ffmpeg_exe()
OUT = r"D:\Pipa Verse\Pipa-Verse\production\pedidos-2026-11-22"
D = os.path.join(os.path.expanduser("~"), "Desktop")
alvo = [("t24_grafite","Grafite bugado"),("t27_primeira_pessoa_pipa","Camera primeira pessoa pipa"),("t28_teclas_manobras","Teclas de manobras"),
        ("t30_skate_sozinho","Skate andando sozinho"),("t31_postes","Postes faltando"),("t32_rampa","Rampa nào sobe de skate e nem de bike"),
        ("t33_corrimao","Nào da pra pular no corrimao de skate")]
m = WhisperModel("medium", device="cpu", compute_type="int8", cpu_threads=12)
for slug, nome in alvo:
    import glob, unicodedata
    v = os.path.join(D, nome + ".mp4")
    if not os.path.exists(v):
        k=[f for f in os.listdir(D) if f.endswith(".mp4") and unicodedata.normalize("NFC",f).lower().startswith(unicodedata.normalize("NFC",nome).lower()[:12])]
        v=os.path.join(D,k[0])
    d = os.path.join(OUT, slug); os.makedirs(os.path.join(d,"quadros"), exist_ok=True)
    subprocess.run([FF,"-y","-loglevel","error","-i",v,"-vf","fps=2,scale=960:-2","-q:v","4",os.path.join(d,"quadros","q_%04d.jpg")])
    raw = subprocess.run([FF,"-loglevel","error","-i",v,"-f","f32le","-ac","1","-ar","16000","-"],capture_output=True).stdout
    segs, info = m.transcribe(np.frombuffer(raw, np.float32), language="pt", beam_size=5)
    linhas = [f"[{s.start:6.1f}s - {s.end:6.1f}s] {s.text.strip()}" for s in segs]
    open(os.path.join(d,"fala.txt"),"w",encoding="utf-8").write(f"Vídeo: {v}\nDuração: {info.duration:.1f}s\nQuadros: quadros/q_NNNN.jpg = 2 por segundo (tempo = (N-1)/2 s)\n\n" + "\n".join(linhas) + "\n")
    print(slug, f"{info.duration:.0f}s", len(linhas), flush=True)
print("FIM")
