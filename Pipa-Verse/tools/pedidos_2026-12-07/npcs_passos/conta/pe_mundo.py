# Pe no espaco do objeto (raiz parada, sem root motion): RootT + RootQ * FootT, em u (x humanScale = m no corpo do jogador).
# Apoio = pe a menos de 2 cm (0,02/0,745 u) da altura minima dele; velocidade do pe no apoio por regressao. Uso: pe_mundo.py <anim>...
import importlib.util, sys, os
aqui = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('v', os.path.join(aqui, 'vel_clipes.py')); v = importlib.util.module_from_spec(spec)
arqs = sys.argv[1:]; sys.argv = ['x']; spec.loader.exec_module(v)
def rot(q, p):
    x,y,z,w = q
    tx = 2*(y*p[2]-z*p[1]); ty = 2*(z*p[0]-x*p[2]); tz = 2*(x*p[1]-y*p[0])
    return (p[0]+w*tx+(y*tz-z*ty), p[1]+w*ty+(z*tx-x*tz), p[2]+w*tz+(x*ty-y*tx))
for path in arqs:
    c, L = v.ler(path); N = 400; dt = L/N
    print(f"== {os.path.basename(path)} ciclo {L:.4f} s = {2/L:.3f} passos/s a 1x")
    for pe in ('LeftFoot', 'RightFoot'):
        P = []
        for i in range(N+1):
            t = i*dt
            R = [v.av(c['RootT.'+a], t) for a in 'xyz']; Q = [v.av(c['RootQ.'+a], t) for a in 'xyzw']
            n = sum(q*q for q in Q) ** 0.5; Q = [q/n for q in Q]
            f = rot(Q, [v.av(c[pe+'T.'+a], t) for a in 'xyz'])
            P.append((R[0]+f[0], R[1]+f[1], R[2]+f[2]))
        ys = [p[1] for p in P]; ymin = min(ys)
        for marg in (0.02, 0.04):
            lim = ymin + marg/0.745
            ap = [i for i in range(N+1) if ys[i] <= lim]
            # trecho continuo mais longo (com a emenda do laco)
            best = []; cur = []
            for i in ap + [i + N + 1 for i in ap]:
                if cur and i == cur[-1] + 1: cur.append(i)
                else:
                    if len(cur) > len(best): best = cur
                    cur = [i]
            if len(cur) > len(best): best = cur
            best = [i for i in best][:N]
            tt = [i*dt for i in best]; zz = [P[i % (N+1)][2] for i in best]
            mt = sum(tt)/len(tt); mz = sum(zz)/len(zz)
            b = sum((a-mt)*(z-mz) for a, z in zip(tt, zz)) / max(1e-9, sum((a-mt)**2 for a in tt))
            print(f"   {pe} apoio(<{marg*100:.0f} cm): {len(best)/N*100:4.1f}% do ciclo, pe recua {zz[0]-zz[-1]:+.3f} u, vel {-b:.3f} u/s = {-b*0.745:.3f} m/s (humanScale 0,745)")
