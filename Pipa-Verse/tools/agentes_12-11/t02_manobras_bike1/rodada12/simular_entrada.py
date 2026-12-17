# t02 rodada12 — simula, sem o Unity, a ENTRADA do bunny hop quadro a quadro (60 q/s, relógio da prova) igual ao Pedalar.cs:
# qPulo 7 → +0,5/q; pedivela MoveTowards(thetaPulo, CADENCIA_MAX·dt); mistura entP = tPulo / max(0,08; tEntraPulo);
# pose = slerp por osso (mundo) entre o clipe do pulo (qP) e o pedalar (qPed = theta), peso do pedalar 1 − entP.
# Joelho medido como o t02_prova11.cs (ângulo quadril–joelho–pé). Uso: python simular_entrada.py
import math, sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
from joelho_clipes import Clipe, joelhos
PULO, PED = Clipe("pose_bmx_bunnyhop"), Clipe("pose_pedalar_bmx")
DT = 1/60; CAD = 110/60*2*math.pi; THETA_PULO = math.pi/2; QA, QI, QPS, QDEC = 11.0, 7.0, 30.0, 16.0
T_ENTRA_AJ = 0.08; GIRO_V45 = 4.5/0.254/2.0
rep = lambda x, L: x - math.floor(x/L)*L
def q_de(theta): return rep(theta/(2*math.pi)*36.0, 36.0)
def simular(theta0, modo, quadros=17, log=False):
    """modo 'r11' = rodada11 (sempre para a frente, mistura = caminho); 'r12' = rodada12."""
    if modo == "r11":
        thP = theta0 + rep(THETA_PULO - theta0, 2*math.pi)
    else:   # rodada12 (patch12.py): volta se a horizontal está até 162° atrás; pedivela a 0,75×CAD; mistura mín. 0,25 s
        fr = rep(THETA_PULO - theta0, 2*math.pi)
        thP = theta0 + (fr - 2*math.pi if 2*math.pi - fr <= 0.9*math.pi else fr)
    vel = CAD if modo == "r11" else 0.75*CAD
    tE = max((QA - QI)/QPS if modo == "r11" else 0.25, abs(thP - theta0)/vel)
    # quadro antes do Espaço: só o pedalar (o pedivela ainda gira com a roda a 4,5 m/s)
    lin = [("ped",) + tuple(joelhos(PED, q_de(theta0)))]
    th, tP, qP = theta0, 0.0, QI
    for k in range(quadros):
        tP += DT
        qP = min(QDEC, qP + 0.5) if qP < QA else qP + 0.5
        th = th + max(-vel*DT, min(vel*DT, thP - th))
        entP = min(1.0, tP/max(T_ENTRA_AJ, tE))
        jE, jD = joelhos(PULO, qP, PED, q_de(th), 1.0 - entP)
        lin.append((qP, jE, jD))
    dj = [max(abs(b[1]-a[1]), abs(b[2]-a[2])) for a, b in zip(lin, lin[1:])]
    if log:
        print("   qP   " + " ".join(f"{('ped' if l[0]=='ped' else '%.2f' % l[0]):>6}" for l in lin))
        print("   joe  " + " ".join(f"{l[1]:3.0f}/{l[2]:<3.0f}"[:7].rjust(7) for l in lin))
        print(f"   tEntra {tE:.3f} s  caminho {abs(thP-theta0):.2f} rad  Δjoelho máx {max(dj):.1f}°/q")
    return max(dj), tE
if __name__ == "__main__":
    # 1) calibrar: o pulo 1 e o pulo 2 da prova11 (log: ped 65/110 → 58/116 ...; ped 96/81 → 101/74 ...)
    LOG1 = [(65,110),(58,116),(53,121),(49,125),(47,128),(45,129),(45,129),(47,128),(50,125),(54,121),(58,116),(63,107),(68,96),(74,87),(79,80),(84,75),(88,71),(93,71)]
    LOG2 = [(96,81),(101,74),(105,68),(107,63),(108,60),(107,58),(105,57),(103,59),(99,61),(94,64),(88,68),(83,70),(78,72),(73,74),(69,74),(68,75),(70,75),(75,80)]
    def erro(theta0, LOG):
        th, tP, qP = theta0, 0.0, QI; thP = theta0 + rep(THETA_PULO - theta0, 2*math.pi); tE = max(4/30, (thP-theta0)/CAD)
        e = [abs(a - b) for a, b in zip(joelhos(PED, q_de(theta0)), LOG[0])]
        for k in range(1, len(LOG)):
            tP += DT; qP = min(QDEC, qP+0.5) if qP < QA else qP+0.5; th += max(-CAD*DT, min(CAD*DT, thP-th))
            entP = min(1, tP/max(T_ENTRA_AJ, tE)); e += [abs(a-b) for a, b in zip(joelhos(PULO, qP, PED, q_de(th), 1-entP), LOG[k])]
        return sum(e)/len(e)
    for nome, LOG in (("pulo 1", LOG1), ("pulo 2", LOG2)):
        best = min((erro(q/36*2*math.pi, LOG), q) for q in [x/20 for x in range(36*20)])
        print(f"calibração {nome}: qPed no Espaço ≈ {best[1]:.2f} (erro médio {best[0]:.1f}° por joelho×quadro)")
        print(" rodada11 simulada:"); simular(best[1]/36*2*math.pi, "r11", log=True)
        print(" rodada12 simulada:"); simular(best[1]/36*2*math.pi, "r12", log=True)
    # 2) todas as fases do pedivela no Espaço (0..36 q, passo 0,1)
    for modo in ("r11", "r12"):
        res = [(simular(q/36*2*math.pi, modo)[0], q) for q in [x/10 for x in range(360)]]
        pior = max(res); ruins = sum(1 for d, q in res if d > 10)
        print(f"{modo}: Δjoelho máx em TODAS as fases = {pior[0]:.1f}°/q (qPed {pior[1]:.1f}); fases > 10: {ruins}/360")
