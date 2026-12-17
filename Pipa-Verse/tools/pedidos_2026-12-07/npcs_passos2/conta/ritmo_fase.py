# Andar lento com o ritmo POR FASE do clipe (saida (b): o corpo anda na velocidade do pe de apoio do clipe). Para cada instante do
# andar_natural: s(fase) = velocidade (u/s, humanScale) com que o pe mais baixo recua no clipe (RootT + RootQ*FootT). Ritmo do quadro =
# v_corpo / (0,745 x escala x s(fase)), limitado a [RMIN, RMAX] x ritmo medio (v / (0,88 x escala)). Simula a 60 q/s, corpo a v constante,
# e mede o arrasto pelo criterio do medidor (pe a <= 2 cm da altura minima; deslocamento horizontal dentro do trecho).
# Tambem imprime a tabela s(fase) em 40 amostras (para o codigo). Uso: ritmo_fase.py <andar_natural.anim> [RMIN RMAX]
import importlib.util, sys, os, math
aqui = os.path.dirname(os.path.abspath(__file__)); base = os.path.join(aqui, '..', '..', 'npcs_passos', 'conta')
spec = importlib.util.spec_from_file_location('v', os.path.join(base, 'vel_clipes.py')); v = importlib.util.module_from_spec(spec)
arq = sys.argv[1]; RMIN = float(sys.argv[2]) if len(sys.argv) > 2 else 0.5; RMAX = float(sys.argv[3]) if len(sys.argv) > 3 else 2.0
sys.argv = ['x']; spec.loader.exec_module(v)
def rot(q, p):
    x,y,z,w = q
    tx = 2*(y*p[2]-z*p[1]); ty = 2*(z*p[0]-x*p[2]); tz = 2*(x*p[1]-y*p[0])
    return (p[0]+w*tx+(y*tz-z*ty), p[1]+w*ty+(z*tx-x*tz), p[2]+w*tz+(x*ty-y*tx))
c, L = v.ler(arq)
def pe(nome, t):
    t = t % L
    f = [v.av(c[nome+'T.'+a], t) for a in 'xyz']
    R = [v.av(c['RootT.'+a], t) for a in 'xyz']; Q = [v.av(c['RootQ.'+a], t) for a in 'xyzw']
    n = sum(q*q for q in Q) ** 0.5; Q = [q/n for q in Q]; g = rot(Q, f)
    return R[1]+g[1], R[2]+g[2]
N = 40
def s_fase(t):
    h = L/400
    best = None
    for nome in ('LeftFoot', 'RightFoot'):
        y0, z0 = pe(nome, t - h); y1, z1 = pe(nome, t + h); y = (y0+y1)/2
        sp = -(z1 - z0)/(2*h)
        if best is None or y < best[0]: best = (y, sp)
    return best[1]
tab = [s_fase(i*L/N) for i in range(N)]
def s_interp(t):
    x = (t % L) / L * N; i = int(x) % N; f = x - int(x)
    return tab[i]*(1-f) + tab[(i+1) % N]*f
def simula(esc, V, modo, T=12.0, dt=1/60):
    H = 0.745*esc; rbase = V/(0.88*esc)
    fase = 0.0; x = 0.0; hist = {'LeftFoot': [], 'RightFoot': []}; tt = 0.0; nciclos = 0
    while tt < T:
        if modo == 'fase':
            s = s_interp(fase); r = V/(H*s) if s > 1e-3 else RMAX*rbase
            r = min(max(r, RMIN*rbase), RMAX*rbase)
        else: r = rbase
        fase += r*dt; x += V*dt; tt += dt
        for nome in hist:
            y, z = pe(nome, fase); hist[nome].append((y*H, x + z*H))
    out = {}
    for nome, P in hist.items():
        P = P[len(P)//4:]   # descarta o comeco
        ymin = min(p[0] for p in P); m = 0.0; cur = []
        for p in P + [(9, 0)]:
            if p[0] <= ymin + 0.02: cur.append(p[1])
            else:
                if len(cur) > 1: m = max(m, max(cur) - min(cur))
                cur = []
        out[nome] = m
    return out, fase / L / T * 2
if __name__ == '__main__':
    print('s(fase) u/s, 40 amostras:', ', '.join(f'{x:.3f}' for x in tab))
    for esc in (0.79, 1.0):
        for V in (0.15, 0.17, 0.25, 0.35, 0.45, 0.80):
            a, cad = simula(esc, V, 'const'); b, cad2 = simula(esc, V, 'fase')
            print(f"escala {esc}: {V:.2f} m/s | ritmo medio constante: E {a['LeftFoot']*100:4.1f} D {a['RightFoot']*100:4.1f} cm ({cad:.2f} passos/s)"
                  f" | ritmo por fase [{RMIN},{RMAX}]: E {b['LeftFoot']*100:4.1f} D {b['RightFoot']*100:4.1f} cm ({cad2:.2f} passos/s, passada {V/cad2:.2f} m)")
