import subprocess, imageio_ffmpeg, sys
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Chão cheio de buracos e o jogador fica caindo fora do mapa.mp4"
subprocess.run([ff, "-hide_banner", "-i", src], capture_output=False)
subprocess.run([ff, "-y", "-loglevel", "error", "-i", src, "-vf", "fps=2,scale=960:-2", "-q:v", "4", r"quadros\q_%04d.jpg"], check=True)
print("ok")
