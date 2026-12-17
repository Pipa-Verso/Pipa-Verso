# 19/11/2026 (T20, som do skate): corta, emenda em laço e normaliza os sons CC0 do Freesound (prévias HQ baixadas em
# <scratchpad>/t20/src) e grava WAV mono 44,1 kHz 16 bits em PipaVerse-Unity63/Assets/PipaVerse/Resources/SomSkate/.
# Uso: python -I preparar_sons.py <pasta_src> <pasta_saida>
# Fontes e licenças: ver FONTES.md nesta pasta.
import sys, subprocess, wave, numpy as np, imageio_ffmpeg

FF = imageio_ffmpeg.get_ffmpeg_exe()
SR = 44100
SRC, OUT = sys.argv[1], sys.argv[2]


def ler(nome):
    r = subprocess.run([FF, '-v', 'error', '-i', f'{SRC}/{nome}.ogg', '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True)
    return np.frombuffer(r.stdout, np.float32).astype(np.float64)


def db(x): return 20 * np.log10(max(float(x), 1e-12))
def rms(x): return float(np.sqrt(np.mean(x ** 2)))


def passa_alta(x, fc):
    # 1ª ordem duas vezes (tira ronco de microfone/vento abaixo de fc)
    a = np.exp(-2 * np.pi * fc / SR)
    for _ in range(2):
        y = np.zeros_like(x); ant_x = 0.0; ant_y = 0.0
        for i in range(len(x)):  # curto o bastante (clipes de poucos segundos)
            ant_y = a * (ant_y + x[i] - ant_x); ant_x = x[i]; y[i] = ant_y
        x = y
    return x


def passa_baixa(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); s = 0.0
    for i in range(len(x)): s = (1 - a) * x[i] + a * s; y[i] = s
    return y


def corte(x, t0, t1, fin=0.004, fout=0.06):
    s = x[int(t0 * SR):int(t1 * SR)].copy()
    ni, no = int(fin * SR), int(fout * SR)
    if ni > 0: s[:ni] *= np.linspace(0, 1, ni)
    if no > 0: s[-no:] *= np.cos(np.linspace(0, np.pi / 2, no)) ** 2
    return s


def ataque(x, t0, t1, limiar_db=-20):
    """corte começando 3 ms antes da 1ª amostra acima de (pico + limiar_db) dentro de [t0, t1]"""
    s = x[int(t0 * SR):int(t1 * SR)]
    lim = np.abs(s).max() * 10 ** (limiar_db / 20)
    i = int(np.argmax(np.abs(s) > lim))
    return t0 + max(0, i - int(0.003 * SR)) / SR


def pico_para(x, alvo_db):
    return x * (10 ** (alvo_db / 20) / max(np.abs(x).max(), 1e-9))


def curto_para(x, alvo_db, teto_db=-1.0):
    """iguala a sensação de volume dos sons curtos: maior RMS em janela de 50 ms = alvo; pico nunca acima do teto"""
    n = int(0.05 * SR)
    m = max(rms(x[i:i + n]) for i in range(0, max(1, len(x) - n), n // 4)) if len(x) > n else rms(x)
    y = x * (10 ** (alvo_db / 20) / max(m, 1e-9))
    pk = np.abs(y).max(); teto = 10 ** (teto_db / 20)
    return y * (teto / pk) if pk > teto else y


def rms_para(x, alvo_db):
    return x * (10 ** (alvo_db / 20) / max(rms(x), 1e-9))


def achatar(x, janela=0.12):
    """tira a curva de volume lenta (grind que começa forte e morre): ganho = rms_medio / rms_local suavizado"""
    n = int(janela * SR)
    env = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, mode='same') + 1e-10)
    alvo = np.median(env)
    g = np.clip(alvo / env, 0.25, 4.0)
    return x * g


def laco(x, cruz=0.4):
    """laço sem emenda: os últimos 'cruz' s entram por cima do começo (potência constante)"""
    X = int(cruz * SR); L = len(x) - X
    y = x[:L].copy()
    t = np.linspace(0, np.pi / 2, X)
    y[:X] = x[:X] * np.sin(t) + x[L:L + X] * np.cos(t)
    return y


def pa(x): return passa_alta(x, 90)


def gravar(nome, x):
    x = np.clip(x, -1, 1)
    with wave.open(f'{OUT}/{nome}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(f'{nome}: {len(x) / SR:.2f} s  rms {db(rms(x)):.1f} dBFS  pico {db(np.abs(x).max()):.1f} dBFS')


# ---------------- rolagem: Freesound 836284 (bruno.auzet), trecho "straight rolling" em asfalto, 110–118,4 s
r = ler('836284_11519060')
s = passa_alta(r[int(109.6 * SR):int(118.6 * SR)], 70)
s = achatar(s, 0.5)                        # sem sobe-desce lento (o volume vem da velocidade no jogo)
gravar('skate_rolar', rms_para(laco(s, 0.6), -20))

# ---------------- remada (pé de tênis arrastando no chão): Freesound 170499 (SpliceSound), 12 arrastos separados por silêncio
p = ler('170499_1480854')
n = int(0.01 * SR)
env = np.sqrt(np.convolve(p ** 2, np.ones(n) / n, mode='same'))
ativo = env > 10 ** (-62 / 20)
seg = []; i = 0
while i < len(ativo):
    if ativo[i]:
        j = i
        while j < len(ativo) and (ativo[j] or (j + int(0.12 * SR) < len(ativo) and ativo[j:j + int(0.12 * SR)].any())): j += 1
        seg.append((i, j)); i = j
    else: i += 1
seg = [(a, b) for a, b in seg if 0.18 * SR < b - a < 1.0 * SR]
seg.sort(key=lambda ab: -rms(p[ab[0]:ab[1]]))
k = 0
for a, b in seg[:5]:
    x = corte(p, max(0, a / SR - 0.005), min(len(p) / SR, b / SR + 0.03), 0.004, 0.05)
    x = passa_baixa(passa_alta(x, 120), 7000)       # piso de cerâmica é mais brilhante que asfalto
    k += 1; gravar(f'skate_remada_{k}', curto_para(x, -16))

# ---------------- pop do ollie (estalo do tail)
o1 = ler('515229_11123146')        # nolimitkid: ollie (pop 0,00 s; pouso 0,48 s)
o2 = ler('348321_6362497')         # BlackNeon1234: dois ollies (pop 1,46/5,43 s; pouso 1,56/5,70 s)
o3 = ler('568406_3248005')         # Sheyvan: ollie interior (pop 0,00 s; pouso 0,33 s)
gravar('skate_pop_1', curto_para(pa(corte(o1, ataque(o1, 0, 0.1), 0.40, 0.002, 0.12)), -12))
# (o 1º pop do 348321 é só tranco de vento/mão no microfone: fora)
# t = ataque(o2, 1.40, 1.53); gravar('skate_pop_X', curto_para(pa(corte(o2, t, t + 0.10, 0.002, 0.04)), -12))
t = ataque(o2, 5.40, 5.50); gravar('skate_pop_2', curto_para(pa(corte(o2, t, t + 0.20, 0.002, 0.08)), -12))
gravar('skate_pop_3', curto_para(pa(corte(o3, ataque(o3, 0, 0.1), 0.30, 0.002, 0.10)), -12))

# ---------------- aterrissagem (4 rodas batendo no chão)
gravar('skate_pouso_1', curto_para(pa(corte(o1, ataque(o1, 0.44, 0.55), 1.00, 0.002, 0.25)), -10))
t = ataque(o2, 1.54, 1.60); gravar('skate_pouso_2', curto_para(pa(corte(o2, t, t + 0.45, 0.002, 0.2)), -10))
t = ataque(o2, 5.66, 5.75); gravar('skate_pouso_3', curto_para(pa(corte(o2, t, t + 0.55, 0.002, 0.25)), -10))
gravar('skate_pouso_4', curto_para(pa(corte(o3, ataque(o3, 0.30, 0.36), 0.80, 0.002, 0.15)), -10))
d = ler('740121_14631530')         # FOSSarts: skate largado com força (pouso pesado, queda alta)
gravar('skate_pouso_forte', curto_para(pa(corte(d, ataque(d, 0.15, 0.30), 1.05, 0.002, 0.3)), -8))

# ---------------- grind (trucks no corrimão de metal): Freesound 655371 (21100495)
g = ler('655371_13723333')
gravar('skate_grind_entra', curto_para(pa(corte(g, ataque(g, 3.95, 4.1), 4.40, 0.002, 0.15)), -14))
a1 = achatar(passa_alta(g[int(4.38 * SR):int(5.32 * SR)], 150)); a2 = achatar(passa_alta(g[int(14.62 * SR):int(15.66 * SR)], 150))
X = int(0.15 * SR); tt = np.linspace(0, np.pi / 2, X)
junto = np.concatenate([a1[:-X], a1[-X:] * np.cos(tt) + a2[:X] * np.sin(tt), a2[X:]])
gravar('skate_grind', rms_para(laco(junto, 0.25), -20))
