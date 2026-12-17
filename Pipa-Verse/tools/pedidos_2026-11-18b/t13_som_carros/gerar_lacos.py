"""T13 (18/11/2026) — laços de som dos veículos do trânsito (Eduardo: "os carros quando passam perto não têm barulho").

Matéria-prima (grátis, já no projeto): pacote "Vehicle - Essentials" da Unity Asset Store (productId 194951, preço Free,
licença Standard Unity Asset Store EULA: uso comercial em jogo, sem atribuição obrigatória) + chiado de pneu no asfalto
SINTETIZADO aqui (ruído filtrado, sem direito de terceiros).

Por que mexer: o laço que tocava (Vehicle_Car_Drive_Exterior_Short_Loop) tem 80 % da energia abaixo de 250 Hz (só ronco
grave, some em caixinha/notebook e debaixo do ambiente da cidade) e um salto na emenda (0,038 contra 0,002 típico =
estalo a cada volta de 5,6 s). Aqui cada laço:
  • mistura motor + rodagem + pneu (o pneu é o que se ouve de verdade num carro passando a 30–60 km/h: 0,5–3 kHz);
  • tira o subgrave (< 45 Hz) e dá presença em 1–3 kHz;
  • emenda em cross-fade de potência igual (sem estalo), conferida: |último − primeiro| ≤ passo típico;
  • mesmo nível RMS (−18 dBFS) e pico ≤ −1 dBFS, mono 44,1 kHz, OGG Vorbis q4.
Uso: python -I gerar_lacos.py <pasta Vehicle_Essentials> <pasta saída>
"""
import os, subprocess, sys
import numpy as np
from scipy import signal

SR = 44100
L = 8.0          # duração do laço (s)
XF = 0.6         # cross-fade da emenda (s)
RMS_ALVO = -18.0


def ler(p):
    import imageio_ffmpeg
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    out = subprocess.run([ff, '-v', 'quiet', '-i', p, '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], capture_output=True).stdout
    return np.frombuffer(out, np.float32).astype(np.float64)


def reamostrar(a, fator):
    """fator < 1 = mais grave e mais longo (como baixar o tom de um motor)."""
    n = int(len(a) / fator)
    return signal.resample_poly(a, n, len(a)) if n != len(a) else a


def trecho(a, ini, dur):
    """Trecho de dur s a partir de ini s, dando volta no clipe se faltar (os clipes da origem já são laços)."""
    n = int(dur * SR); i0 = int(ini * SR) % len(a)
    reps = int(np.ceil((i0 + n) / len(a))) + 1
    return np.tile(a, reps)[i0:i0 + n]


def norm_rms(a, db):
    r = np.sqrt(np.mean(a ** 2)) + 1e-12
    return a * (10 ** (db / 20) / r)


def pneu(dur, semente, banda=(450, 2600), mod_hz=0.35):
    """Chiado de pneu no asfalto: ruído rosa filtrado em banda + leve ondulação lenta (textura do asfalto)."""
    rng = np.random.default_rng(semente)
    n = int(dur * SR)
    w = rng.standard_normal(n)
    # rosa (−3 dB/oitava) aproximado pelo filtro de Paul Kellet
    b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]; aa = [1, -2.494956002, 2.017265875, -0.522189400]
    p = signal.lfilter(b, aa, w)
    sos = signal.butter(2, banda, btype='bandpass', fs=SR, output='sos')
    p = signal.sosfilt(sos, p)
    t = np.arange(n) / SR
    env = 1 + 0.12 * np.sin(2 * np.pi * mod_hz * t + rng.uniform(0, 6.28)) + 0.06 * np.sin(2 * np.pi * 1.7 * mod_hz * t + rng.uniform(0, 6.28))
    return p * env


def eq(a, presenca_db=4.0):
    sos_hp = signal.butter(2, 45, btype='highpass', fs=SR, output='sos')
    a = signal.sosfilt(sos_hp, a)
    # presença: soma uma banda 1–3 kHz (prato largo)
    sos_bp = signal.butter(2, [1000, 3000], btype='bandpass', fs=SR, output='sos')
    g = 10 ** (presenca_db / 20) - 1
    return a + g * signal.sosfilt(sos_bp, a)


def laco(a):
    """a tem L+XF s: os últimos XF s são misturados (potência igual) sobre os primeiros XF s → laço de L s sem emenda."""
    n = int(L * SR); x = int(XF * SR)
    a = a[:n + x].copy()
    t = np.linspace(0, np.pi / 2, x)
    entra, sai = np.sin(t), np.cos(t)
    a[:x] = a[:x] * entra + a[n:n + x] * sai
    return a[:n]


def gravar_ogg(a, p):
    import imageio_ffmpeg
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    pk = np.abs(a).max()
    if pk > 10 ** (-1 / 20): a = a * (10 ** (-1 / 20) / pk)
    raw = a.astype(np.float32).tobytes()
    subprocess.run([ff, '-v', 'quiet', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', '4', p], input=raw, check=True)


def main(origem, saida):
    os.makedirs(saida, exist_ok=True)
    C = lambda *p: ler(os.path.join(origem, 'Vehicle_Car', *p))
    V = lambda *p: ler(os.path.join(origem, 'Vehicle_Van', *p))
    D = L + XF
    rodar = C('Vehicle_Car_Drive', 'Vehicle_Car_Drive_Exterior_Loop.wav')
    rpm2k = C('Vehicle_Car_Engine', 'Vehicle_Car_Engine_2000_RPM_Rear_Exterior_Loop.wav')
    rpm1k = C('Vehicle_Car_Engine', 'Vehicle_Car_Engine_1000_RPM_Rear_Exterior_Loop.wav')
    marcha = C('Vehicle_Car_Engine', 'Vehicle_Car_Engine_Idle_Exterior_Loop_02.wav')
    van_rodar = V('Vehicle_Van_Drive', 'Vehicle_Van_Drive_Exterior_Loop_01.wav')
    van_motor = V('Vehicle_Van_Engine', 'Vehicle_Van_Idle_Exterior_Front_Loop_01.wav')

    receitas = {
        # carro comum (sedã/hatch/kia): rodagem + motor a 2000 rpm + pneu
        'veiculo_carro_a': [(rodar, 0.0, 1.0, -21), (rpm2k, 0.0, 1.0, -25), ('pneu', 11, (500, 2600), -23)],
        # carro velho/pequeno (fusca, chevette, compacto, perua): motor mais "seco" a 1000 rpm um pouco acima + pneu mais claro
        'veiculo_carro_b': [(rodar, 6.0, 1.04, -23), (rpm1k, 2.0, 1.12, -22), (marcha, 1.0, 1.0, -30), ('pneu', 23, (600, 3000), -24)],
        # pesado (ônibus, caminhões, furgão): diesel da van mais grave + rodagem da van + pneu largo e grave
        'veiculo_pesado': [(van_motor, 0.0, 0.78, -20), (van_rodar, 0.0, 0.9, -24), (rodar, 3.0, 0.85, -27), ('pneu', 37, (300, 1800), -22)],
    }
    for nome, camadas in receitas.items():
        soma = np.zeros(int(D * SR))
        for c in camadas:
            if isinstance(c[0], str):
                _, sem, banda, db = c
                parte = pneu(D, sem, banda)
            else:
                src, ini, fator, db = c
                parte = trecho(reamostrar(src, fator) if fator != 1.0 else src, ini, D)
            soma += norm_rms(parte, db)
        a = laco(eq(soma))
        a = norm_rms(a, RMS_ALVO)
        destino = os.path.join(saida, nome + '.ogg')
        gravar_ogg(a, destino)
        b = ler(destino)
        S = np.abs(np.fft.rfft(b)); f = np.fft.rfftfreq(len(b), 1 / SR)
        grave = (S[f < 250] ** 2).sum() / (S ** 2).sum()
        meio = ((S[(f >= 500) & (f < 4000)]) ** 2).sum() / (S ** 2).sum()
        emenda = abs(b[-1] - b[0]); passo = np.median(np.abs(np.diff(b)))
        rms = 20 * np.log10(np.sqrt(np.mean(b ** 2))); pk = 20 * np.log10(np.abs(b).max())
        print(f"{nome}: {len(b)/SR:.2f}s RMS {rms:.1f} dBFS pico {pk:.1f} | grave<250 {grave:.2f} 0,5–4 kHz {meio:.2f} | emenda {emenda:.4f} (passo {passo:.4f}) | {os.path.getsize(destino)//1024} KB")


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
