import subprocess, imageio_ffmpeg
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Pouso planando ta bugando as pernas.mp4"
out = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-01\07_pouso_planando\quadros"
# 5,6 s a 7,6 s, 15 qps, resolucao cheia, recorte central em volta do jogador
cmd = [ff, "-hide_banner", "-y", "-ss", "6.45", "-i", src, "-t", "0.6",
       "-vf", "fps=30,crop=iw*0.32:ih*0.42:iw*0.28:ih*0.50", "-q:v", "2", out + "\\r_%04d.jpg"]
r = subprocess.run(cmd, capture_output=True, text=True)
print(r.stderr[-600:])
