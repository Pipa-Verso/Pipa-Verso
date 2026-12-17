# t11 (12/11/2026): porte em Python de Pipa.Passo + Rival.Update (fase 1, molecada "vivo" do Missao) para medir o tremor
# da pipa do NPC fora do Unity (o Unity está disputado). Passo fixo 1/60 s (Jogo.FIXED_DT), 4 subpassos (Pipa.SUBPASSOS),
# mão parada a 1,3 m, vento padrão (7 m/s, rajadas 0,25). Tri.Cruz(a,b) = Vector3.Cross(b,a).
# Uso: python sim_rival.py [antes|depois] [segundos] [semente]
import math, random, sys
import numpy as np

MODO = sys.argv[1] if len(sys.argv) > 1 else "antes"   # antes | depois | ou lista: bico,linha,puxada
FIX = set(["bico", "linha", "puxada"]) if MODO == "depois" else set(MODO.split(",")) - {"antes"}
DUR = float(sys.argv[2]) if len(sys.argv) > 2 else 60
SEED = int(sys.argv[3]) if len(sys.argv) > 3 else 1


def V(*a): return np.array(a, float)
def nrm(v):
    m = np.linalg.norm(v)
    return v / m if m > 1e-12 else v * 0
def cruz(a, b): return np.cross(b, a)   # Tri.Cruz
def wrap(a):
    r = math.fmod(a, 2 * math.pi)
    if r > math.pi: r -= 2 * math.pi
    if r < -math.pi: r += 2 * math.pi
    return r
def smooth(x, a, b):
    t = min(1, max(0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)
def mt(a, b, d): return min(b, a + d) if b > a else max(b, a - d)   # MoveTowards

RHO, G = 1.225, 9.81
GIRO_SOLTAR, VENTO_CURVA, VENTO_BICO, VENTO_DERIVA = 5., .6, .9, .35
VIVO_LADO, VIVO_FREQ, EMB_F, EMB_D, EMB_C = 1.5, 1.8, 3., 1.6, .12
CAB, CAB_F, PX_D, PX_MIN, PX_MAX = .5, 2.6, .25, 1.2, 2.8
# DEPOIS (constantes do patch em Rival.cs)
import os
BICO_V0, BICO_MAX, BICO_SUAVE, PULL0 = 2.5, 1.2, 3.0, 5.0
FOLGA_AJUSTE = float(os.environ.get('FOLGA', '0.3')); GANHO_LINHA = float(os.environ.get('GANHO', '2'))


class Vento:
    def __init__(s): s.vel, s.dirg, s.raj, s.t = 7., 20., .25, 0.
    def amostra(s, p):
        t = s.t; px = -p[0]; hf = .7 + .3 * min(1, max(0, p[1]) / 20); r = s.raj
        gust = 1 + r * (.6 * math.sin(t * .7 + px * .02) + .4 * math.sin(t * 1.9 + p[2] * .03))
        ang = math.radians(s.dirg) + r * .5 * math.sin(t * .37 + p[1] * .05); sp = s.vel * hf * gust
        return V(-math.sin(ang) * sp, r * s.vel * .15 * math.sin(t * 1.3 + px * .05), -math.cos(ang) * sp)
    def base(s):
        a = math.radians(s.dirg)
        return V(-math.sin(a), 0, -math.cos(a))


class Pipa:
    def __init__(s, w, hand):
        s.w = w; s.mass, s.area, s.drag, s.lift = .25, .5, .45, 1.3
        s.stability, s.slackSpin, s.slackLength = 1.4, 1.6, .8      # Rival: stability 1,4, slackSpin 1,6
        s.pull, s.rel, s.relSlack, s.steerSpeed, s.maxLine = 5., 8., 1.2, 2.4, 70.
        s.pos = hand + V(0, 3, 0); s.vel = V(0, 0, 0); s.lineLength = 3.; s.heading = 0.
        s.tension = 0.; s.taut = 0.; s.giro = 0.; s.spinDir = 1.
        s.assistActive = False; s.assistTarget = s.pos.copy(); s.assistSpeed = 9.; s.assistStrength = 30.
        s.d = V(0, 1, 0); s.giroSoltarMult = 1.

    def bico(s):
        up = nrm(V(0, 1, 0) - s.d * s.d[1])
        s.side = nrm(cruz(s.d, up)); s.nose = up * math.cos(s.heading) + s.side * math.sin(s.heading)

    def passo(s, dt, c, anchor):
        before = s.lineLength
        if c['pull']: s.lineLength -= s.pull * dt
        elif c['release']:
            d0 = np.linalg.norm(s.pos - anchor)
            s.lineLength = max(s.lineLength, min(s.lineLength + s.rel * dt, d0 + s.relSlack))
        s.lineLength = min(max(s.lineLength, 1.5), s.maxLine); rate = (s.lineLength - before) / dt
        sol = c['release'] and not c['pull']
        s.giro = mt(s.giro, 1. if sol else 0., dt * (3 if sol else 1.5))
        g = s.giro * s.giroSoltarMult
        wind = s.w.amostra(s.pos); app = wind - s.vel; sp = np.linalg.norm(app); q = .5 * RHO * sp * sp
        s.d = nrm(s.pos - anchor); s.bico()
        wd = app / sp if sp > 1e-4 else V(0, 0, 0)
        power = min(1, max(0, np.dot(wd, s.d) * 1.8)); t0 = s.taut
        vm = np.linalg.norm(wind)
        vl = np.dot(wind - s.d * np.dot(wind, s.d), s.side) / vm if vm > 1e-3 else 0
        up2 = nrm(s.nose - wd * np.dot(s.nose, wd))
        F = V(0, -G * s.mass, 0) + wd * (s.drag * s.area * q) + up2 * (s.lift * s.area * q * power * (.25 + .75 * t0)) - s.vel * .02
        F = F + s.side * (vl * VENTO_DERIVA * s.area * .5 * RHO * vm * vm * (.3 + .7 * t0))
        s.vel = s.vel + F * (dt / s.mass)
        if s.assistActive:
            to = s.assistTarget - s.pos; m = np.linalg.norm(to)
            if m > .3:
                to = to * min(s.assistSpeed, m * 1.2) / m
                s.vel = s.vel + (to - s.vel) * (1 - math.exp(-s.assistStrength * dt))
        s.pos = s.pos + s.vel * dt
        tn = 0; dd = s.pos - anchor; nd = np.linalg.norm(dd)
        if nd > s.lineLength:
            dd = dd / nd; s.pos = anchor + dd * s.lineLength; rad = np.dot(s.vel, dd)
            if rad > rate: s.vel = s.vel - dd * (rad - rate); tn = s.mass * (rad - rate) / dt
        s.tension += (tn - s.tension) * min(1, dt * 4)
        sl = s.lineLength - np.linalg.norm(s.pos - anchor)
        s.taut += (1 - smooth(sl, .1, s.slackLength) - s.taut) * min(1, dt * 10)
        tt = s.taut
        if c['steer'] != 0: s.spinDir = math.copysign(1, c['steer'])
        elif g <= 0 and abs(vl) > .05: s.spinDir = math.copysign(1, vl)
        s.heading += s.spinDir * s.slackSpin * (1 - tt) * dt
        s.heading += s.spinDir * GIRO_SOLTAR * g * dt
        s.heading -= wrap(s.heading) * s.stability * (.3 + .7 * tt) * (1 - g) * dt
        sgn = math.copysign(1, c['steer']) if c['steer'] != 0 else 0
        af = min(1.9, max(.4, 1 + VENTO_CURVA * sgn * vl * 1.5))
        s.heading += c['steer'] * s.steerSpeed * af * (1 - .7 * g) * dt
        s.heading += vl * VENTO_BICO * tt * (1 - g) * dt
        s.heading = wrap(s.heading)

    def update(s, dt, hand, c):
        for _ in range(4): s.passo(dt / 4, c, hand)
        s.d = nrm(s.pos - hand); s.bico()


class Rival:
    def __init__(s, k, w, hand):
        s.k, s.w, s.hand = k, w, hand; s.timer = 0; s.fase = 3.7; s.alc, s.alt, s.des = 25., 20., 0.
        s.assist = 9.; s.firm = 30.; s.sobra = 1.; s.embAte = -1; s.pxAte = -1; s.prox = 0; s.phase = 0; s.alvoBico = 0.

    def update(s, dt, T):
        s.timer += dt; k = s.k; c = {'pull': False, 'release': False, 'steer': 0.}
        wd = s.w.base(); lado = nrm(cruz(V(0, 1, 0), wd))
        k.giroSoltarMult = 1.; k.pull = PULL0
        if s.phase == 0:
            lugar = s.hand + wd * s.alc + lado * s.des; lugar[1] = s.hand[1] + s.alt
            cor = lugar - s.hand; L = np.linalg.norm(cor)
            k.assistActive = True; k.assistTarget = s.hand + cor / L * min(L, max(6, k.lineLength + 4))
            k.assistSpeed = s.assist; k.assistStrength = s.firm
            c['release'] = k.lineLength < L
            if k.lineLength > min(24, L - 2) and k.pos[1] - s.hand[1] > min(12, s.alt - 2): s.phase = 1
            return c
        vai = math.sin(T * .23 + s.fase) * 3.5
        tgt = s.hand + wd * s.alc + lado * (s.des + vai); tgt[1] = s.hand[1] + s.alt + math.sin(T * .31 + s.fase * 1.7) * 2
        tgt = tgt + lado * (math.sin(s.timer * VIVO_FREQ + s.fase * 3.1) * VIVO_LADO)
        if s.timer >= s.embAte and random.random() < EMB_C * dt: s.embAte = s.timer + EMB_D
        if s.timer < s.embAte:
            u = 1 - (s.embAte - s.timer) / EMB_D; tgt[1] -= math.sin(u * math.pi) * EMB_F
        k.assistActive = True; k.assistTarget = tgt; k.assistSpeed = s.assist; k.assistStrength = s.firm
        need = np.linalg.norm(tgt - s.hand)
        if "linha" in FIX and k.lineLength < need:
            # DEPOIS: no lugar, a linha acompanha o lugar pedido aos poucos (GANHO_LINHA/s, até FOLGA_AJUSTE além da distância da
            # pipa), sem o giro nem a barriga de "dar linha" do carretel
            dist = np.linalg.norm(k.pos - s.hand)
            k.lineLength = max(k.lineLength, min(k.lineLength + min(k.rel, (need - k.lineLength) * GANHO_LINHA) * dt, dist + FOLGA_AJUSTE))
        elif "linha" not in FIX and k.lineLength < need - 1: c['release'] = True
        elif k.lineLength > need + s.sobra: c['pull'] = True
        if s.timer >= s.prox: s.pxAte = s.timer + PX_D; s.prox = s.timer + random.uniform(PX_MIN, PX_MAX)
        if s.timer < s.pxAte:
            c['pull'] = True; c['release'] = False
            if "puxada" in FIX:
                u = 1 - (s.pxAte - s.timer) / PX_D   # DEPOIS: puxadinha com rampa (mesmo 1,25 m), sem o tranco de 0 -> 5 m/s
                k.pull = PULL0 * math.pi / 2 * math.sin(math.pi * min(1, max(0, u)))
        if k.lineLength < 10: c['pull'] = False; c['release'] = True
        if k.lineLength > k.maxLine - 1: c['release'] = False
        ld = nrm(k.pos - s.hand); up = nrm(V(0, 1, 0) - ld * ld[1]); side = nrm(cruz(ld, up))
        vs, vu = np.dot(k.vel, side), np.dot(k.vel, up)
        if "bico" not in FIX:
            want = math.atan2(vs, vu)
            st = max(-1, min(1, wrap(want - k.heading) * 1.5))
        else:
            # DEPOIS: bico segue a velocidade só quando ela existe (viés BICO_V0 para cima), limitado a ±BICO_MAX e suavizado
            want = max(-BICO_MAX, min(BICO_MAX, math.atan2(vs, vu + BICO_V0)))
            s.alvoBico += wrap(want - s.alvoBico) * min(1, dt * BICO_SUAVE)
            st = max(-1, min(1, wrap(s.alvoBico - k.heading) * 1.5))
        st = max(-1, min(1, st + math.sin(s.timer * CAB_F + s.fase) * CAB))
        c['steer'] = st
        return c


def rodar():
    random.seed(SEED); w = Vento(); hand = V(0, 1.3, 0); k = Pipa(w, hand); r = Rival(k, w, hand)
    dt = 1 / 60; T = 0; regs = []
    while T < DUR + 20:
        w.t += dt; T += dt
        c = r.update(dt, T); k.update(dt, hand, c)
        if T > 20:
            f = -k.d; u = nrm(k.nose - f * np.dot(k.nose, f)); rg = np.cross(u, f)
            regs.append((k.pos.copy(), np.stack([rg, u, f]), k.heading, c['release'] and not c['pull'], r.phase))
    return regs


def medir(regs):
    ang = []
    for i in range(1, len(regs)):
        R = regs[i][1] @ regs[i - 1][1].T
        ang.append(math.degrees(math.acos(max(-1, min(1, (np.trace(R) - 1) / 2)))))
    ang = np.array(ang)
    pj = np.array([np.linalg.norm(regs[i][0] - 2 * regs[i - 1][0] + regs[i - 2][0]) * 1000 for i in range(2, len(regs))])
    hd = np.degrees([r[2] for r in regs]); acc = np.abs(np.diff(ang))
    print(f"[{MODO} -> {sorted(FIX)}] semente {SEED}: {len(regs)} quadros a 60 q/s, fase {regs[-1][4]}")
    print(f"  giro da pipa por quadro (°): média {ang.mean():.2f}  p95 {np.percentile(ang, 95):.2f}  máx {ang.max():.2f}  quadros >3° {np.mean(ang > 3) * 100:.1f}%")
    print(f"  tranco do giro |Δgiro| (°/quadro²): média {acc.mean():.3f}  p95 {np.percentile(acc, 95):.3f}  máx {acc.max():.2f}")
    print(f"  bico (°): faixa {hd.min():.0f}..{hd.max():.0f}  desvio {hd.std():.1f}  tempo com bico além de ±90° {np.mean(np.abs(hd) > 90) * 100:.1f}%")
    print(f"  tranco de posição |2ª dif.| (mm/quadro²): média {pj.mean():.2f}  p95 {np.percentile(pj, 95):.2f}  máx {pj.max():.1f}")
    print(f"  giro de soltar ligado: {np.mean([r[3] for r in regs]) * 100:.1f}% dos quadros")


if __name__ == "__main__":
    medir(rodar())
