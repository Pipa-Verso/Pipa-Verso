# Troca andar<->parado: o pe plantado durante a mistura (fade linear de FADE s, como o Personagem.AplicarPesos).
#  andar->parado: o andar sai CONGELADO (velocidade 0) na fase f0 e o idle_peso entra; corpo parado. pe = (1-w)*P_andar(f0) + w*P_idle.
#  parado->andar: o andar entra na fase f0 com o ritmo por fase (ritmo_fase.py) e o corpo ja a v; o idle sai. pe = (1-w)*P_idle + w*(x + P_andar(f)).
# Arrasto = deslocamento horizontal do pe enquanto esta a <= 2 cm da sua altura minima na troca + 1 s depois (criterio do medidor).
# Mistura de pose: aproximada pela mistura das posicoes dos pes (o Humanoid mistura musculos; para pes no chao a diferenca e pequena).
# Uso: troca.py <andar_natural.anim> <idle_peso.anim>
import importlib.util, sys, os
aqui = os.path.dirname(os.path.abspath(__file__))
an, idl = sys.argv[1], sys.argv[2]; sys.argv = ['x', an]
spec = importlib.util.spec_from_file_location('rf', os.path.join(aqui, 'ritmo_fase.py')); rf = importlib.util.module_from_spec(spec); spec.loader.exec_module(rf)
ci, Li = rf.v.ler(idl)
def pe_idle(nome):
    ys = []; zs = []; xs = []
    for i in range(50):
        t = i*Li/50
        f = [rf.v.av(ci[nome+'T.'+a], t) for a in 'xyz']; R = [rf.v.av(ci['RootT.'+a], t) for a in 'xyz']
        Q = [rf.v.av(ci['RootQ.'+a], t) for a in 'xyzw']; n = sum(q*q for q in Q)**0.5; Q = [q/n for q in Q]; g = rf.rot(Q, f)
        ys.append(R[1]+g[1]); zs.append(R[2]+g[2])
    return sum(ys)/len(ys), sum(zs)/len(zs)
PI = {n: pe_idle(n) for n in ('LeftFoot', 'RightFoot')}
def arrasto(traj):
    ymin = min(p[0] for p in traj); m = 0.0; cur = []
    for p in traj + [(9, 0)]:
        if p[0] <= ymin + 0.02: cur.append(p[1])
        else:
            if len(cur) > 1: m = max(m, max(cur)-min(cur))
            cur = []
    return m
def parar(esc, f0, fade, dt=1/60):
    H = 0.745*esc; out = []
    for n in PI:
        ya, za = rf.pe(n, f0); yi, zi = PI[n]; traj = []
        t = 0.0
        while t < fade + 1.0:
            w = min(1.0, t/fade) if fade > 0 else 1.0
            traj.append((((1-w)*ya + w*yi)*H, ((1-w)*za + w*zi)*H)); t += dt   # corpo parado
        out.append(arrasto(traj))
    return out
ATRASO_Q = 2   # quadros em que o corpo ja anda e o andar ainda nao entrou (vReal = menor de 2 quadros: 2 quadros de atraso)
def iniciar(esc, V, f0, fade, dt=1/60):
    H = 0.745*esc; rbase = V/(0.88*esc); out = []
    hist = {n: [] for n in PI}; fase = f0; x = 0.0; t = 0.0; q = 0
    while t < fade + 1.0 + ATRASO_Q*dt:
        q += 1
        if q <= ATRASO_Q:
            for n in PI:
                yi, zi = PI[n]; hist[n].append((yi*H, zi*H))
            x += V*dt; t += dt; continue
        tt = t - ATRASO_Q*dt
        w = min(1.0, tt/fade) if fade > 0 else 1.0
        s = rf.s_interp(fase); r = V/(H*s) if s > 1e-3 else rf.RMAX*rbase; r = min(max(r, rf.RMIN*rbase), rf.RMAX*rbase)
        for n in PI:
            ya, za = rf.pe(n, fase); yi, zi = PI[n]
            hist[n].append((((1-w)*yi + w*ya)*H, (1-w)*(zi*H) + w*(za*H) + x))   # o corpo (x) leva os dois clipes
        fase += r*dt; x += V*dt; t += dt   # o andar entra tocando no ritmo inteiro (o Playable nao escala o tempo pelo peso)
    return [arrasto(hist[n]) for n in PI]
if __name__ == '__main__':
    L = rf.L
    for esc in (0.79, 1.0):
        for fade in (0.3, 0.15):
            ps = [(max(parar(esc, i*L/40, fade)), i) for i in range(40)]
            ok = [i for m, i in ps if m <= 0.05]
            print(f"escala {esc} fade {fade}s andar->parado: pior {max(ps)[0]*100:.1f} cm, melhor {min(ps)[0]*100:.1f} cm (fase {min(ps)[1]}/40); fases <= 5 cm: {ok}")
            for V in (0.15, 0.45, 0.8):
                ps2 = [(max(iniciar(esc, V, i*L/40, fade)), i) for i in range(40)]
                ok2 = [i for m, i in ps2 if m <= 0.05]
                print(f"    parado->andar {V} m/s: pior {max(ps2)[0]*100:.1f}, melhor {min(ps2)[0]*100:.1f} cm (fase {min(ps2)[1]}/40); fases <= 5 cm: {ok2}")
