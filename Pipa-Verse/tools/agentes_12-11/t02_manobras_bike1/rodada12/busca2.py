# t02 rodada12 — busca 2: regra de sentido do pedivela (para a frente, ou VOLTA quando o caminho para trás é curto: roda livre da BMX),
# velocidade do pedivela e mistura mínima. Mede nas fases dos 2 pulos da prova11 (11,15 e 26,95 q, calibradas pelo log, ±1,5 q)
# e em TODAS as fases. Uso: python busca2.py
import math, sys, itertools
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
from joelho_clipes import Clipe, joelhos
PULO, PED = Clipe("pose_bmx_bunnyhop"), Clipe("pose_pedalar_bmx")
DT = 1/60; CAD = 110/60*2*math.pi; THP = math.pi/2
rep = lambda x, L: x - math.floor(x/L)*L
qd = lambda th: rep(th/(2*math.pi)*36.0, 36.0)
def caminho(theta0, volta):
    fr = rep(THP - theta0, 2*math.pi)                     # para a frente (rodada11)
    return -(2*math.pi - fr) if (2*math.pi - fr) <= volta else fr   # volta o pedivela só se o caminho para trás ≤ 'volta' rad
def caso(theta0, volta, vel, t0, quadros=None):
    d = caminho(theta0, volta); tE = max(t0, abs(d)/vel)
    n = quadros or int(math.ceil(tE/DT)) + 3
    prev = joelhos(PED, qd(theta0)); th = theta0; qP = 7.0; m = 0.0
    for k in range(1, n + 1):
        qP = min(31.0, qP + 0.5); th += max(-vel*DT, min(vel*DT, theta0 + d - th))
        cur = joelhos(PULO, qP, PED, qd(th), 1.0 - min(1.0, k*DT/tE))
        m = max(m, abs(cur[0]-prev[0]), abs(cur[1]-prev[1])); prev = cur
    return m, tE
PROVA = [11.15, 26.95]
def avaliar(volta, vel, t0):
    pr = [caso((q + j)/36*2*math.pi, volta, vel, t0)[0] for q in PROVA for j in (-1.5, -0.75, 0, 0.75, 1.5)]
    exato = [caso(q/36*2*math.pi, volta, vel, t0, 18)[0] for q in PROVA]
    tod = [caso(q/36*2*math.pi, volta, vel, t0) for q in [x/4 for x in range(144)]]
    return exato, max(pr), max(t[0] for t in tod), max(t[1] for t in tod)
if __name__ == "__main__":
    print("rodada11:", avaliar(0.0, CAD, 4/30))
    res = []
    for volta, f, t0 in itertools.product((0.0, math.pi/4, math.pi/2, 2*math.pi/3, 0.9*math.pi), (1.0, 0.75), (4/30, 0.17, 0.2, 0.25)):
        ex, pr, tod, tE = avaliar(volta, CAD*f, t0); res.append((pr, ex, tod, tE, volta, f, t0))
    for r in sorted(res, key=lambda r: (r[0], r[3]))[:20]:
        print(f"prova±1,5q máx {r[0]:4.1f} | exato pulo1/pulo2 {r[1][0]:4.1f}/{r[1][1]:4.1f} | todas as fases {r[2]:4.1f} | tEntra máx {r[3]:.3f} s | volta≤{math.degrees(r[4]):.0f}° vel {r[5]:.2f}×CAD t0 {r[6]:.3f}")
