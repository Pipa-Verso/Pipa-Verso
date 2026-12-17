import subprocess, imageio_ffmpeg
ff = imageio_ffmpeg.get_ffmpeg_exe()
src = r"C:\Users\Usuário\Desktop\Chão cheio de buracos e o jogador fica caindo fora do mapa.mp4"
subprocess.run([ff, "-y", "-loglevel", "error", "-ss", "8.0", "-t", "1.6", "-i", src, "-vf", "fps=10,scale=960:-2", "-q:v", "4", r"quadros_queda\z_%03d.jpg"], check=True)
from PIL import Image
import glob
fs = sorted(glob.glob(r"quadros_queda\z_*.jpg"))
W,H=480,270
sh=Image.new("RGB",(W*4,H*4))
for i,f in enumerate(fs[:16]):
    sh.paste(Image.open(f).resize((W,H)),((i%4)*W,(i//4)*H))
sh.save("folha_queda.jpg",quality=85); print(len(fs))
