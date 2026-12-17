"""Envelope (dB a cada 0,5 s) e centroide espectral de clipes, para escolher laços estáveis."""
import sys, numpy as np, os
sys.path.insert(0, os.path.dirname(__file__))
from medir_wav import ler
for p in sys.argv[1:]:
    a,sr=ler(p); h=sr//2
    env=[20*np.log10(np.sqrt(np.mean(a[i:i+h]**2))+1e-9) for i in range(0,len(a)-h,h)]
    S=np.abs(np.fft.rfft(a[:sr*4]*np.hanning(len(a[:sr*4])))); f=np.fft.rfftfreq(len(a[:sr*4]),1/sr)
    cen=(S*f).sum()/S.sum(); low=(S[f<250]**2).sum()/(S**2).sum()
    print(os.path.basename(p)[:50], f"sr={sr} centro={cen:.0f}Hz grave<250={low:.2f}", ' '.join(f"{e:.0f}" for e in env))
