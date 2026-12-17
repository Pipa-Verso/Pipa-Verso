import subprocess, imageio_ffmpeg, sys
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Colisão fantasma.mp4"
subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-i", src, "-vf", "fps=2,scale=960:-2", "-q:v", "4", r"quadros\q_%04d.jpg"], check=True)
r = subprocess.run([ff, "-i", src], capture_output=True, text=True, encoding="utf-8", errors="replace")
print([l for l in r.stderr.splitlines() if "Duration" in l or "Stream" in l])
