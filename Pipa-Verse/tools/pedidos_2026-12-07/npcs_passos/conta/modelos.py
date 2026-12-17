# Compara duas leituras do espaco do FootT no clipe correr: (A) pe = RootT + RootQ*FootT (FootT relativo a raiz do corpo);
# (B) pe = FootT direto (sem somar a raiz). Para cada uma: arrasto previsto pelo criterio do medidor de 07/12 (pe a <= 2 cm da
# altura minima; deslocamento horizontal dentro do trecho) com a Duda (escala 0,79, corpo 5,40 m/s, v_nat 6,2 -> ritmo 1,10),
# e a velocidade do pe nas janelas usadas antes (descida/apoio). Uso: modelos.py <correr.anim>
import importlib.util, sys, os
aqui = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('v', os.path.join(aqui, 'vel_clipes.py')); v = importlib.util.module_from_spec(spec)
arq = sys.argv[1]; sys.argv = ['x']; spec.loader.exec_module(v)
def rot(q, p):
    x,y,z,w = q
    tx = 2*(y*p[2]-z*p[1]); ty = 2*(z*p[0]-x*p[2]); tz = 2*(x*p[1]-y*p[0])
    return (p[0]+w*tx+(y*tz-z*ty), p[1]+w*ty+(z*tx-x*tz), p[2]+w*tz+(x*ty-y*tx))
c, L = v.ler(arq); N = 600
def pe(nome, t, modo):
    f = [v.av(c[nome+'T.'+a], t) for a in 'xyz']
    if modo == 'B': return f[1], f[2]
    R = [v.av(c['RootT.'+a], t) for a in 'xyz']; Q = [v.av(c['RootQ.'+a], t) for a in 'xyzw']
    n = sum(q*q for q in Q) ** 0.5; Q = [q/n for q in Q]; g = rot(Q, f)
    return R[1]+g[1], R[2]+g[2]
def arrasto(modo, esc, V, r):
    H = 0.745*esc; out = {}
    for nome in ('LeftFoot', 'RightFoot'):
        P = [pe(nome, i*L/N, modo) for i in range(N)]
        ys = [p[0]*H for p in P]; ymin = min(ys)
        idx = [i for i in range(N) if ys[i] <= ymin + 0.02]
        seg = []; cur = []
        for i in idx + [j+N for j in idx]:
            if cur and i == cur[-1]+1: cur.append(i)
            else:
                if cur: seg.append(cur)
                cur = [i]
        seg.append(cur); m = 0
        for s in seg:
            s = s[:N]; zs = [V*(i*L/N/r) + P[i % N][1]*H for i in s]; m = max(m, max(zs)-min(zs))
        out[nome] = m
    return out
for modo in 'AB':
    a = arrasto(modo, 0.79, 5.4, 5.4/(6.2*0.79))
    best = min((max(arrasto(modo, 0.79, x/100, 1.0).values()), x/100/0.79) for x in range(100, 700, 10))
    print(f"modelo {modo}: Duda (6,2; ritmo 1,10) arrasto E {a['LeftFoot']*100:.1f} / D {a['RightFoot']*100:.1f} cm (medido no Play: 26,5)"
          f" | razao que minimiza: v_nat {best[1]:.2f} m/s -> {best[0]*100:.1f} cm")
