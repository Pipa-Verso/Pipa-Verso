import imageio_ffmpeg, subprocess, os
exe = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Visão primeira pessoa.mp4"
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "quadros", "q_%04d.jpg")
subprocess.run([exe, "-hide_banner", "-loglevel", "error", "-i", src, "-vf", "fps=2,scale=960:-2", "-q:v", "4", out], check=True)
print(len(os.listdir(os.path.dirname(out))))
