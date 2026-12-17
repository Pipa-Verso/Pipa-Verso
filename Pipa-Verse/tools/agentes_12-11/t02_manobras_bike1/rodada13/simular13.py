# t02 rodada13 — = rodada12/busca2.py com o pedalar da mistura PRESO À BIKE (origem/rotação da bike: arfagem do pulo, PitchPulo
# de bmx_bunnyhop_bike.json, q12 = 3,5° … q16 = 20,7°). Joelho como o t02_prova mede. Uso: python simular13.py
import json, math, os, sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
from joelho_clipes import Clipe, slerp, rot, ang, RES
PULO, PED = Clipe("pose_bmx_bunnyhop"), Clipe("pose_pedalar_bmx")
PITCH = json.load(open(os.path.join(RES, "bmx_bunnyhop_bike.json"), encoding="utf-8-sig"))["pitch_graus"]
DT = 1/60; CAD = 110/60*2*math.pi; THP = math.pi/2; VOLTA, VEL, T0 = 0.9*math.pi, 0.75*CAD, 0.25
rep = lambda x, L: x - math.floor(x/L)*L
qd = lambda th: rep(th/(2*math.pi)*36.0, 36.0)
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz)
def pitch(q):
    q = min(max(q, 0), len(PITCH)-1); a = int(q); b = min(a+1, len(PITCH)-1); return PITCH[a] + (PITCH[b]-PITCH[a])*(q-a)
def joe(qP, qPed, m, preso):
    P = (math.sin(math.radians(-pitch(qP))/2), 0.0, 0.0, math.cos(math.radians(-pitch(qP))/2)) if preso else (0, 0, 0, 1)
    o = []
    for l in ("Left", "Right"):
        th = slerp(PULO.D(qP, l+"UpLeg"), qmul(P, PED.D(qPed, l+"UpLeg")), m); sh = slerp(PULO.D(qP, l+"Leg"), qmul(P, PED.D(qPed, l+"Leg")), m)
        o.append(180 - ang(rot(th, (0, -1, 0)), rot(sh, (0, -1, 0))))
    return o
def caso(theta0, preso):
    fr = rep(THP - theta0, 2*math.pi); d = fr - 2*math.pi if 2*math.pi - fr <= VOLTA else fr
    tE = max(T0, abs(d)/VEL); n = int(math.ceil(tE/DT)) + 3
    prev = joe(7.0, qd(theta0), 1.0, False); th = theta0; qP = 7.0; mx = 0.0
    for k in range(1, n+1):
        qP = min(31.0, qP + 0.5); th += max(-VEL*DT, min(VEL*DT, theta0 + d - th))
        cur = joe(qP, qd(th), 1 - min(1, k*DT/tE), preso)
        mx = max(mx, abs(cur[0]-prev[0]), abs(cur[1]-prev[1])); prev = cur
    return mx
for preso in (False, True):
    ex = [caso(q/36*2*math.pi, preso) for q in (11.15, 26.95)]
    pr = max(caso((q+j)/36*2*math.pi, preso) for q in (11.15, 26.95) for j in (-1.5, -0.75, 0, 0.75, 1.5))
    tod = [caso(q/36*2*math.pi, preso) for q in [x/4 for x in range(144)]]
    print(f"{'rodada13 (pedalar preso à bike)' if preso else 'rodada12 (pedalar no chão)     '}: pulo1 {ex[0]:.1f} pulo2 {ex[1]:.1f} °/q | ±1,5 q {pr:.1f} | todas as fases {max(tod):.1f} (>10: {sum(t > 10 for t in tod)}/144)")
