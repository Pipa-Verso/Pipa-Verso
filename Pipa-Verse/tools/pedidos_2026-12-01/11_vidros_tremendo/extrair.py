import subprocess, imageio_ffmpeg, os
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Vidros dos prédios tremendo.mp4"
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "quadros", "q_%04d.jpg")
subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-i", src, "-vf", "fps=2,scale=960:-2", "-q:v", "4", out], check=True)
r = subprocess.run([ff, "-i", src], capture_output=True, text=True)
print([l for l in r.stderr.splitlines() if "Duration" in l or "Video" in l])
