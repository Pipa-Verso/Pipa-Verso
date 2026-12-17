"""Emenda do laço: salto |último−primeiro| comparado ao percentil 99 dos saltos entre amostras vizinhas, e RMS dos 50 ms
antes/depois da emenda (o laço tocado 2x seguidas). Estalo = salto acima do p99 ou degrau de nível > 1,5 dB."""
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from medir_wav import ler
for p in sys.argv[1:]:
    a, sr = ler(p); d = np.abs(np.diff(a)); p99 = np.percentile(d, 99); s = abs(a[0]-a[-1]); w = int(0.05*sr)
    r1 = 20*np.log10(np.sqrt(np.mean(a[-w:]**2))); r2 = 20*np.log10(np.sqrt(np.mean(a[:w]**2)))
    ok = s <= p99 and abs(r1-r2) < 1.5
    print(f"{os.path.basename(p)}: salto {s:.4f} p99 {p99:.4f} | nível antes {r1:.1f} depois {r2:.1f} dB -> {'SEM ESTALO' if ok else 'ESTALO'}")
