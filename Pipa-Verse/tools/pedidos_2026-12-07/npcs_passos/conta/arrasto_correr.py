# Arrasto do pe plantado (criterio do medidor de 07/12: pe a <= 2 cm da sua altura minima; arrasto = deslocamento horizontal
# do pe dentro do trecho plantado) para um clipe tocado no ritmo r com o corpo a V m/s, corpo na escala esc (humanScale 0,745).
# Uso: arrasto_correr.py <anim> <esc>
import importlib.util, sys, os
aqui = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('v', os.path.join(aqui, 'vel_clipes.py')); v = importlib.util.module_from_spec(spec)
arq, esc = sys.argv[1], float(sys.argv[2]); sys.argv = ['x']; spec.loader.exec_module(v)
def rot(q, p):
    x,y,z,w = q
    tx = 2*(y*p[2]-z*p[1]); ty = 2*(z*p[0]-x*p[2]); tz = 2*(x*p[1]-y*p[0])
    return (p[0]+w*tx+(y*tz-z*ty), p[1]+w*ty+(z*tx-x*tz), p[2]+w*tz+(x*ty-y*tx))
c, L = v.ler(arq); N = 600
pes = {}
for pe in ('LeftFoot', 'RightFoot'):
    P = []
    for i in range(N):
        t = i*L/N
        R = [v.av(c['RootT.'+a], t) for a in 'xyz']; Q = [v.av(c['RootQ.'+a], t) for a in 'xyzw']
        n = sum(q*q for q in Q) ** 0.5; Q = [q/n for q in Q]
        f = rot(Q, [v.av(c[pe+'T.'+a], t) for a in 'xyz'])
        P.append((R[1]+f[1], R[2]+f[2]))
    pes[pe] = P
H = 0.745 * esc
def arrasto(r, V):
    # um ciclo do clipe dura L/r s; amostra o pe no mundo (z) e acha os trechos plantados
    pior = {}
    for pe, P in pes.items():
        ys = [p[0]*H for p in P]; ymin = min(ys)
        plant = [y <= ymin + 0.02 for y in ys]
        # trechos (com a emenda do laco)
        idx = [i for i in range(N) if plant[i]]
        if not idx: continue
        seg = []; cur = []
        for i in idx + [j + N for j in idx]:
            if cur and i == cur[-1] + 1: cur.append(i)
            else:
                if cur: seg.append(cur)
                cur = [i]
        seg.append(cur)
        m = 0.0
        for s in seg:
            s = s[:N]
            zs = [V * (i * L / N / r) + P[i % N][1] * H for i in s]
            m = max(m, max(zs) - min(zs))
        pior[pe] = m
    return pior
print(f"clipe {os.path.basename(arq)} ciclo {L:.4f} s, escala {esc}")
# velocidade que zera o arrasto no ritmo 1 (varre V)
melhor = min(((max(arrasto(1.0, V/100).values()), V/100) for V in range(50, 900, 5)))
print(f"  ritmo 1: menor arrasto {melhor[0]*100:.1f} cm com o corpo a {melhor[1]:.2f} m/s -> v_natural no apoio = {melhor[1]/esc:.2f} m/s na escala 1")
for r, V in [(5.4/(6.2*esc), 5.4), (1.0, 6.2*esc), (1.0, melhor[1])]:
    a = arrasto(r, V)
    print(f"  ritmo {r:.2f}, corpo {V:.2f} m/s ({2*r/L:.2f} passos/s): arrasto E {a['LeftFoot']*100:.1f} cm / D {a['RightFoot']*100:.1f} cm")
