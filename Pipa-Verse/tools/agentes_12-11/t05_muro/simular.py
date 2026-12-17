# t05: simula FORA do Unity o t05_muro_apl.cs lendo a malha do disco: volta de raios antes/depois (só faces da frente, como o PhysX)
import numpy as np, collections
from malha import ler
m = ler(r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset')
V = np.array(m['v']); T = np.array(m['t']).reshape(-1, 3)
def acrescentar(V, T):
    xs = sorted(set(np.round(V[(abs(V[:, 2] + 110) < .01) & (V[:, 0] > -40.01) & (V[:, 0] < 40.01), 0], 3)))
    if not xs or xs[0] > -39.99: xs.insert(0, -40.)
    if xs[-1] < 39.99: xs.append(40.)
    b0 = len(V); nv = [];
    for x in xs:
        for y in (0., 13.): nv.append((x, y, -110.))
    nt = []
    for i in range(len(xs) - 1):
        A = b0 + i * 2; B, C, D = A + 1, A + 2, A + 3; nt += [(B, D, A), (A, D, C)]
    return np.vstack([V, nv]), np.vstack([T, nt]), xs
def volta(V, T):
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; e1, e2 = b - a, c - a; nrm = np.cross(e1, e2)
    def ray(o, d):
        o = np.array(o, float); d = np.array(d, float)
        front = nrm @ d < 0
        p = np.cross(d, e2); det = (e1 * p).sum(1); ok = front & (abs(det) > 1e-12)
        inv = np.where(ok, 1 / np.where(ok, det, 1), 0); s = o - a
        u = (s * p).sum(1) * inv; q = np.cross(s, e1); v = (q @ d) * inv; t = (e2 * q).sum(1) * inv
        ok &= (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 0)
        if not ok.any(): return None
        return o + d * t[ok].min()
    res = collections.Counter(); tot = collections.Counter(); ex = {}
    def R(o, d, esp, lado):
        tot[lado] += 1; h = ray(o, d)
        if h is not None and abs((h[2] if abs(d[2]) > .5 else h[0]) - esp) < .05: res[lado] += 1
        else: ex.setdefault(lado, []).append((o, None if h is None else np.round(h, 2)))
    for x in np.arange(-84.75, 84.76, 0.5):
        bloco = -40 < x < 40
        for y in np.arange(0.25, (13 if bloco else 9) - .05, 0.5): R((x, y, -140), (0, 0, 1), -110 if bloco else -79.5, 'NORTE_bloco13' if bloco else 'NORTE_patamar9')
        for y in np.arange(0.25, 13 - .05, 0.5):
            a_ = 43 if y < 3 else (8 if x < 12 else -14) if y < 6 else -46 if y < 9 else (-79.4 if bloco else None)
            if a_ is not None: R((x, y, 70), (0, 0, -1), a_, 'SUL_degrau' + ('3' if y < 3 else '6' if y < 6 else '9' if y < 9 else '13'))
    for z in np.arange(-109.75, 42.76, 0.5):
        bloco = z < -79.5
        hL = 13 if bloco else 9 if z < -46 else 6 if z < -14 else 3
        hO = 13 if bloco else 9 if z < -46 else 6 if z < 8 else 3
        for y in np.arange(0.25, hL - .05, .5): R((120, y, z), (-1, 0, 0), 40 if bloco else 85, 'X+_bloco13' if bloco else 'X+_vila')
        for y in np.arange(0.25, hO - .05, .5): R((-120, y, z), (1, 0, 0), -40 if bloco else -85, 'X-_bloco13' if bloco else 'X-_vila')
        if -14 < z < 8:
            for y in np.arange(3.25, 6 - .05, .5): R((120, y, z), (-1, 0, 0), 12, 'X+_degrau6_x12')
    for k in sorted(tot): print(f'   {k}: {res[k]}/{tot[k]}', ('ex: ' + str(ex[k][:2])) if k in ex else '')
    return sum(res.values()), sum(tot.values())
print('ANTES'); print(volta(V, T))
V2, T2, xs = acrescentar(V, T); print('cortes', xs, 'tris novos', len(T2) - len(T))
print('DEPOIS'); print(volta(V2, T2))
