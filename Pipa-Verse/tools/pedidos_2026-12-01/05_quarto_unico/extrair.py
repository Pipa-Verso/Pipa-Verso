# Extrai quadros dos dois vídeos do quarto (antes/depois). Uso: python extrair.py [fps]
import subprocess, sys, os
import imageio_ffmpeg
ff = imageio_ffmpeg.get_ffmpeg_exe()
fps = sys.argv[1] if len(sys.argv) > 1 else "2"
aqui = os.path.dirname(os.path.abspath(__file__))
desk = os.path.join(os.path.expanduser("~"), "Desktop")
for nome, pasta in (("Quarto antes.mp4", "quadros_antes"), ("Quarto depois.mp4", "quadros_depois")):
    src = os.path.join(desk, nome)
    out = os.path.join(aqui, pasta, "q_%04d.jpg")
    r = subprocess.run([ff, "-hide_banner", "-i", src], capture_output=True, text=True, errors="replace")
    for l in r.stderr.splitlines():
        if "Duration" in l or "Video:" in l:
            print(nome, l.strip())
    subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-y", "-i", src,
                    "-vf", f"fps={fps},scale=960:-2", "-q:v", "4", out], check=True)
    print(pasta, len(os.listdir(os.path.join(aqui, pasta))))
