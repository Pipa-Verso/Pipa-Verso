# t13 rodada 4 (13/11): porte da pipa do JOGADOR (Pipa.Passo sem puxada/assist/corte + PilotoAutomatico, Pipa.cs:566-778) e do
# Jogo.MaoDaLinha (Jogo.cs:647-664, já com o patch t13), com o vento do sim do t11 (7 m/s, dir 20°, rajadas 0,25).
# Reproduz a prova3: pipa no ar com ~27 m de linha, mouse 4 s parado / 1,5 s +450 px/s / 3 s parado / 1,5 s -450 px/s / 3 s parado,
# e mede o lado da pipa (m, perpendicular ao vento) no fim de cada fase. Uso: python sim_mouse.py [variante]
import sys, os, math, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "t11_pipas_tremendo", "sim"))
import sim_rival as S
V, nrm, wrap = S.V, S.nrm, S.wrap
RHO, G = 1.225, 9.81
GIRO_SOLTAR, VENTO_CURVA, VENTO_BICO, VENTO_DERIVA = 5., .6, .9, .35
AUTO_INT, AUTO_INT_MAX, AUTO_VOLTA = .5, 12., 2.5
AUTO_BICO, AUTO_AMORT, AUTO_BICO_MAX, AUTO_RESPOSTA, AUTO_VEL, AUTO_SEGURA = .09, .14, .7, 4., 8., 3.5
MOUSE_LINHA, VOLTA_LINHA, GIRO_BICO, MOUSE_PARADO = 1/90, 1.2, 2.4, .15
def cruz(a, b): return np.cross(b, a)
def smooth(x, a, b):
    t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

class Pipa:
    def __init__(s, w, hand, var):
        s.w, s.var = w, var
        s.mass, s.area, s.drag, s.lift, s.stab, s.slackSpin, s.slackLength = .25, .5, .45, 1.3, 3., 1.2, .8
        s.rel, s.relSlack, s.maxLine = 8., 1.2, 50.
        s.pos = hand + w.base() * 5 + V(0, 4, 0); s.vel = V(0, 0, 0); s.lineLength = np.linalg.norm(s.pos - hand)
        s.heading = 0.; s.taut = 1.; s.giro = 0.; s.spinDir = 1.; s.alvo = float('nan'); s.integ = 0.; s.segurando = False
        s.d = V(0, 1, 0)
    def bico(s):
        up = s.d * 0 + V(0, 1, 0) - s.d * s.d[1]; up = nrm(up)
        s.side = nrm(cruz(s.d, up)); s.nose = up * math.cos(s.heading) + s.side * math.sin(s.heading)
    def passo(s, dt, c, anchor):
        before = s.lineLength
        if c['release']:
            d0 = np.linalg.norm(s.pos - anchor); s.lineLength = max(s.lineLength, min(s.lineLength + s.rel * dt, d0 + s.relSlack))
        s.lineLength = min(max(s.lineLength, 1.5), s.maxLine); rate = (s.lineLength - before) / dt
        sol = c['release']
        s.giro = S.mt(s.giro, 1. if sol else 0., dt * (3 if sol else 1.5))
        wind = s.w.amostra(s.pos); app = wind - s.vel; sp = np.linalg.norm(app); q = .5 * RHO * sp * sp
        s.d = nrm(s.pos - anchor); s.bico()
        wd = app / sp if sp > 1e-4 else V(0, 0, 0)
        power = min(1, max(0, np.dot(wd, s.d) * 1.8)); t0 = s.taut
        vm = np.linalg.norm(wind)
        vl = np.dot(wind - s.d * np.dot(wind, s.d), s.side) / vm if vm > 1e-3 else 0
        up2 = s.nose - wd * np.dot(s.nose, wd); up2 = nrm(up2)
        F = V(0, -G * s.mass, 0) + wd * (s.drag * s.area * q) + up2 * (s.lift * s.area * q * power * (.25 + .75 * t0)) - s.vel * .02
        F = F + s.side * (vl * VENTO_DERIVA * s.area * .5 * RHO * vm * vm * (.3 + .7 * t0))
        s.vel = s.vel + F * (dt / s.mass)
        s.pos = s.pos + s.vel * dt
        dd = s.pos - anchor; nd = np.linalg.norm(dd)
        if nd > s.lineLength:
            dd = dd / nd; s.pos = anchor + dd * s.lineLength; rad = np.dot(s.vel, dd)
            if rad > rate: s.vel = s.vel - dd * (rad - rate)
        sl = s.lineLength - np.linalg.norm(s.pos - anchor)
        s.taut += (1 - smooth(sl, .1, s.slackLength) - s.taut) * min(1, dt * 10)
        tt = s.taut; st = c['steer']
        if st != 0: s.spinDir = math.copysign(1, st)
        elif s.giro <= 0 and abs(vl) > .05: s.spinDir = math.copysign(1, vl)
        s.heading += s.spinDir * s.slackSpin * (1 - tt) * dt
        s.heading += s.spinDir * GIRO_SOLTAR * s.giro * dt
        s.heading -= wrap(s.heading) * s.stab * (.3 + .7 * tt) * (1 - s.giro) * dt
        steerSpeed = GIRO_BICO * (1.6 + 1.6 * min(1, s.lineLength / s.maxLine))
        af = min(1.9, max(.4, 1 + VENTO_CURVA * (math.copysign(1, st) if st else 0) * vl * 1.5))
        s.heading += st * steerSpeed * af * (1 - .7 * s.giro) * dt
        s.heading += vl * VENTO_BICO * tt * (1 - s.giro) * dt
        s.piloto(dt, c, anchor)
        s.heading = wrap(s.heading)
    def piloto(s, dt, c, anchor):
        ag = s.pos - anchor
        rumo = math.degrees(math.atan2(ag[0], ag[2]))
        lim = 0.05
        s.segurando = (not c['release']) and abs(c['steer']) < lim and s.giro < .05
        if not s.segurando or math.isnan(s.alvo):
            s.alvo = rumo
            if 'integ_keep' not in s.var: s.integ = 0.
            return
        da = math.radians(((s.alvo - rumo + 180) % 360) - 180)
        ca, sa = math.cos(da), math.sin(da)   # Quaternion.AngleAxis(da, up) * ag  (Unity: rotação horária vista de cima)
        rot = V(ag[0] * ca + ag[2] * sa, ag[1], -ag[0] * sa + ag[2] * ca)
        alvo = anchor + rot
        erro = np.dot(alvo - s.pos, s.side)
        s.integ = min(AUTO_INT_MAX, max(-AUTO_INT_MAX, s.integ + erro * dt * (4 if 'int4' in s.var else 1)))
        lat = np.dot(s.vel, s.side)
        bicoAlvo = min(AUTO_BICO_MAX, max(-AUTO_BICO_MAX, erro * AUTO_BICO - lat * AUTO_AMORT))
        s.heading += wrap(bicoAlvo - s.heading) * min(1, dt * AUTO_RESPOSTA)
        voltar = min(AUTO_VEL, max(-AUTO_VEL, erro * AUTO_VOLTA + s.integ * AUTO_INT))
        s.vel = s.vel + s.side * ((voltar - lat) * (1 - math.exp(-AUTO_SEGURA * dt)))

LINHA = float(os.environ.get('LINHA', '27'))
FPS = float(os.environ.get('FPS', '60'))   # 10 = editor da Fase D: 1 quadro real 0,1 s, no máx 3 passos de 1/60 (Jogo.cs:16)
def rodar(var="", verbose=True):
    w = S.Vento(); hand = V(0, 1.3, 0); k = Pipa(w, hand, var); dt = 1 / 60; t = 0
    direita = nrm(np.cross(V(0, 1, 0), w.base()))   # perpendicular ao vento (horizontal)
    def lado(): return float(np.dot(k.pos - hand, direita))
    def step(c):
        nonlocal t
        w.t = t
        for _ in range(4): k.passo(dt / 4, c, hand)
        t += dt
    # subir como a prova3: 4 s sem linha, pulsos 1 s / 1,5 s até 12 m ou 35 m
    while t < 4: step({'release': False, 'steer': 0.})
    while k.lineLength < LINHA and t < 60:
        t0 = t
        while t - t0 < 1: step({'release': True, 'steer': 0.})
        while t - t0 < 2.5: step({'release': False, 'steer': 0.})
    t0 = t
    while t - t0 < 2: step({'release': False, 'steer': 0.})
    mao = 0.; parado = 99.; res = []
    for nome, dur, px in [("parado", 4, 0), ("mouse DIREITA", 1.5, 450), ("parado", 3, 0), ("mouse ESQUERDA", 1.5, -450), ("parado", 3, 0)]:
        l0 = lado(); t0 = t; hold = n = 0
        treal = 0.; fr = 1 / FPS; passos = min(3, max(1, round(fr * 60)))
        while treal < dur:
            dx = px * fr
            parado = 0. if abs(dx) > .01 else parado + fr
            mao = min(1, max(-1, mao + dx * MOUSE_LINHA)); mao *= math.exp(-VOLTA_LINHA * fr)
            if parado > MOUSE_PARADO: mao = 0. if 'corte' in var else S.mt(mao, 0., fr * 3)
            for _ in range(passos): step({'release': False, 'steer': mao}); hold += k.segurando; n += 1
            treal += fr
        res.append((nome, lado() - l0))
        if verbose: print(f"  [{nome:15s}] {dur} s (real): lado {lado() - l0:+5.1f} m  (lado agora {lado():+5.1f})  altura {k.pos[1]-hand[1]:4.1f}  linha {k.lineLength:4.1f}  piloto {100*hold/n:3.0f}%")
    return res

if __name__ == "__main__":
    print("variante:", sys.argv[1] if len(sys.argv) > 1 else "atual (código de Assets)")
    rodar(sys.argv[1] if len(sys.argv) > 1 else "")
