# Mesma fórmula de SomPlim.cs (29/10/2026, item 9): gera plim.wav para ouvir fora do jogo.
import math, struct, wave, os
TAXA, DUR, F0 = 44100, 0.7, 1760.0
mult, amp, tau = [1, 2.756, 5.404, 2], [1, .42, .16, .12], [.17, .075, .035, .11]
n = round(DUR*TAXA); s = []
for i in range(n):
    t = i/TAXA; v = sum(a*math.exp(-t/ta)*math.sin(2*math.pi*F0*m*t) for m, a, ta in zip(mult, amp, tau))
    s.append(v*min(1, t/0.002)*min(1, max(0, (DUR-t)/0.04)))
pk = max(abs(x) for x in s); s = [x*0.8/pk for x in s]
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "plim.wav")
with wave.open(out, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(TAXA)
    w.writeframes(b"".join(struct.pack("<h", int(x*32767)) for x in s))
# medição: nível em janelas de 50 ms
for k in range(0, n, int(0.1*TAXA)):
    seg = s[k:k+int(0.05*TAXA)]; rms = math.sqrt(sum(x*x for x in seg)/len(seg))
    print(f"{k/TAXA:.2f}s rms={rms:.3f} ({20*math.log10(max(rms,1e-9)):.1f} dBFS)")
print(out, n, "amostras")
