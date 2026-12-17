import subprocess, sys, imageio_ffmpeg
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Pouso planando ta bugando as pernas.mp4"
out = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-01\07_pouso_planando\quadros"
fps = sys.argv[1] if len(sys.argv) > 1 else "2"
pref = sys.argv[2] if len(sys.argv) > 2 else "q"
ss = sys.argv[3] if len(sys.argv) > 3 else None
dur = sys.argv[4] if len(sys.argv) > 4 else None
cmd = [ff, "-hide_banner", "-y"]
if ss: cmd += ["-ss", ss]
cmd += ["-i", src]
if dur: cmd += ["-t", dur]
cmd += ["-vf", f"fps={fps},scale=960:-2", "-q:v", "3", out + "\\" + pref + "_%04d.jpg"]
r = subprocess.run(cmd, capture_output=True, text=True)
print(r.stderr[-1500:])
