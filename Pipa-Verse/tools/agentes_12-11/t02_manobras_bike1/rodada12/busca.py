# t02 rodada12 — busca da correção: todas as fases do pedivela no Espaço (0..36 q, passo 0,25), Δjoelho máx do quadro antes do
# Espaço até a mistura acabar (+3 quadros), clipe a 0,5 q/quadro (no chão a 30 q/s; no ar ~igual nos pulos da prova).
import math, sys, itertools
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
from joelho_clipes import Clipe, joelhos
PULO, PED = Clipe("pose_bmx_bunnyhop"), Clipe("pose_pedalar_bmx")
DT = 1/60; CAD = 110/60*2*math.pi; THP = math.pi/2
rep = lambda x, L: x - math.floor(x/L)*L
qd = lambda th: rep(th/(2*math.pi)*36.0, 36.0)
def caso(theta0, curto, vel, t0, curva):
    d = (rep(THP - theta0 + math.pi, 2*math.pi) - math.pi) if curto else rep(THP - theta0, 2*math.pi)
    tE = max(t0, abs(d)/vel)
    n = int(math.ceil(tE/DT)) + 3
    prev = joelhos(PED, qd(theta0)); th = theta0; qP = 7.0; m = 0.0
    for k in range(1, n + 1):
        qP = min(31.0, qP + 0.5); th += max(-vel*DT, min(vel*DT, theta0 + d - th))
        u = min(1.0, k*DT/tE); w = u*u*(3-2*u) if curva == "s" else u
        cur = joelhos(PULO, qP, PED, qd(th), 1.0 - w)
        m = max(m, abs(cur[0]-prev[0]), abs(cur[1]-prev[1])); prev = cur
    return m, tE
def avaliar(curto, vel, t0, curva):
    r = [caso(q/36*2*math.pi, curto, vel, t0, curva) for q in [x/4 for x in range(144)]]
    return max(x[0] for x in r), max(x[1] for x in r), sum(1 for x in r if x[0] > 10)
if __name__ == "__main__":
    res = []
    for curto, f, t0, curva in itertools.product((False, True), (1.0, 0.75, 0.5), (0.133, 0.2, 0.25, 0.3, 0.35, 0.4), ("l", "s")):
        dj, tE, ruins = avaliar(curto, CAD*f, t0, curva)
        res.append((dj, curto, f, t0, curva, tE, ruins))
    for r in sorted(res)[:25]:
        print(f"Δjoelho {r[0]:5.1f}°/q | curto={r[1]} vel={r[2]:.2f}×CAD t0={r[3]:.3f} curva={r[4]} | tEntra máx {r[5]:.3f} s | fases>10: {r[6]}/144")
    print("rodada11 (frente, 1×CAD, 0,133, linear):", avaliar(False, CAD, 0.133, "l"))
