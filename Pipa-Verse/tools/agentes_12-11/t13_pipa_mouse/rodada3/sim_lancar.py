# t13 rodada3: por que a pipa caiu na prova2? Simula (porte de Pipa.Passo feito pelo t11, sim_rival.py) o lançamento como em
# Pipa.Lancar (mão + vento*5 m, 4 m acima) e 3 jeitos de dar linha. Chão = altura da mão - 1,3 m (pipa "Caida" abaixo disso).
import sys, os, math, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "t11_pipas_tremendo", "sim"))
import sim_rival as S
def roda(nome, regra, T=20.0, dt=1/60):
    w = S.Vento(); hand = S.V(0, 1.3, 0); k = S.Pipa(w, hand)
    k.pos = hand + w.base() * 5 + S.V(0, 4, 0); k.lineLength = np.linalg.norm(k.pos - hand); k.taut = 1
    t = 0; caiu = None; hmax = 0
    while t < T:
        w.t = t; c = {'pull': False, 'release': regra(t, k), 'steer': 0.}
        k.update(dt, hand, c); t += dt
        h = k.pos[1] - hand[1]; hmax = max(hmax, h)
        if h < -1.3 and caiu is None: caiu = t; break
    print(f"{nome:42s} caiu={'%.1f s' % caiu if caiu else 'não'}  altura final {k.pos[1]-hand[1]:5.1f} m  máx {hmax:5.1f}  linha {k.lineLength:4.1f} m")
roda("prova2: linha 8 s seguidos desde o lançamento", lambda t, k: t < 8)
roda("sem dar linha (como a t29_prova2: 4 s)", lambda t, k: False)
roda("espera 4 s, depois pulsos 1 s / 1,5 s parado", lambda t, k: t > 4 and ((t - 4) % 2.5) < 1.0 and k.lineLength < 30)
