# T11 (18/11/2026): versões tratadas dos laços de ambiente — pássaros/crianças "estourando":
# agudos (2–8 kHz, onde está o piado/grito) abaixados, compressão rápida dos picos, limitador e nível RMS final igual ao original.
import subprocess, sys, numpy as np, imageio_ffmpeg, os
sys.path.insert(0, os.path.dirname(__file__)); from medir_clipes import medir, dec
FF = imageio_ffmpeg.get_ffmpeg_exe(); A = "PipaVerse-Unity63/Assets/"; OUT = os.path.join(os.path.dirname(__file__), "ambiente")
JOBS = [
 ("cidade_dia_eq", "Gregor Quendel - Free General Ambience Sounds/City Ambience - Park - Spring - With birds, cars, and planes.wav", "treble=g=-6:f=3000:t=s:w=0.7", -16),
 ("passaros_eq",   "Nature - Essentials/Ambiance_Forest_Birds_Loop_Stereo.wav", "treble=g=-7:f=2800:t=s:w=0.7", -24),
 ("criancas_eq",   "Gregor Quendel - Free General Ambience Sounds/Crowd - School excursion.wav", "treble=g=-5:f=2500:t=s:w=0.7", -16),
]
for nome, src, eq, pico_alvo in JOBS:
    o = medir(A + src)
    tmp = os.path.join(OUT, nome + "_tmp.wav")
    filt = f"{eq},acompressor=threshold=-30dB:ratio=5:attack=2:release=120:knee=4"
    subprocess.run([FF, "-v", "error", "-y", "-i", A + src, "-af", filt, "-c:a", "pcm_f32le", tmp], check=True)
    x = dec(tmp).astype(np.float64)
    # nível RMS igual ao original, depois limitador de pico (ganho instantâneo, volta 150 ms) no alvo
    x *= 10 ** ((o["rms_db"] - 20 * np.log10(np.sqrt((x ** 2).mean()))) / 20)
    teto = 10 ** (pico_alvo / 20); k = 1 - np.exp(-1 / (0.15 * 44100)); g = 1.0
    m = np.abs(x).max(1); ga = np.empty(len(x))
    for i in range(len(x)):
        need = teto / m[i] if m[i] > teto else 1.0
        g += (1 - g) * k
        if g > need: g = need
        ga[i] = g
    x *= ga[:, None]
    raw = os.path.join(OUT, nome + "_raw.f32"); x.astype(np.float32).tofile(raw)
    ogg = os.path.join(OUT, nome + ".ogg")
    subprocess.run([FF, "-v", "error", "-y", "-f", "f32le", "-ar", "44100", "-ac", "2", "-i", raw, "-c:a", "libvorbis", "-q:a", "6", ogg], check=True)
    os.remove(raw); os.remove(tmp)
    n = medir(ogg)
    print(nome, "ANTES", o, "\n   DEPOIS", n)
