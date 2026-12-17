"""T13: espectro dos WAVs da prova (AudioListener) quando o carro-alvo está a < 10 m: nível em banda grave (<250 Hz), média
(0,5–4 kHz, o que uma caixinha/notebook reproduz e o ouvido mais percebe) e total. Uso: python -I analisar.py <pasta evidência>"""
import sys, os, csv, wave, numpy as np
P = sys.argv[1]
rows = list(csv.DictReader(open(os.path.join(P, 't13_log.csv'))))
for nome in ['antes1', 'antes2', 'depois1', 'depois2', 'depois3']:
    w = wave.open(os.path.join(P, f't13_{nome}.wav')); sr = w.getframerate()
    a = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float64).reshape(-1, 2).mean(1) / 32768
    ts = [float(r['t']) for r in rows if r['passo'] == nome and r['d_carro'] and float(r['d_carro']) < 10]
    t0 = float([r for r in rows if r['passo'] == nome][0]['t'])
    if not ts: print(nome, 'sem janela < 10 m'); continue
    i0, i1 = int((min(ts) - t0) * sr), int((max(ts) - t0 + 0.1) * sr)
    x = a[i0:i1] * np.hanning(i1 - i0)
    S = np.abs(np.fft.rfft(x)) ** 2; f = np.fft.rfftfreq(len(x), 1 / sr); N = (np.hanning(i1 - i0) ** 2).sum()
    db = lambda m: 10 * np.log10(2 * S[m].sum() / N / len(x) + 1e-12)
    print(f"{nome}: {max(ts)-min(ts)+0.1:.1f} s a <10 m | total {db(f>20):6.1f} dBFS | grave<250 {db((f>20)&(f<250)):6.1f} | 0,5–4 kHz {db((f>=500)&(f<4000)):6.1f} | fração grave {S[(f>20)&(f<250)].sum()/S[f>20].sum():.2f}")
