# t17 rodada7 — confere no .anim importado (sem Unity) se as pernas esquerda e direita fazem o MESMO movimento meia passada
# defasado (o ciclo calculado é simétrico). Com o avatar montado da pose do quadro 0 (rodada 6) a diferença era 0,2–0,8 músculo.
# Uso: python simetria.py <arquivo.anim> [limite=0.06]   → sai 0 se simétrico
import sys, os
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ler_anim import curvas
c = curvas(sys.argv[1]); lim = float(sys.argv[2]) if len(sys.argv) > 2 else 0.06
n = len(c["Left Upper Leg Front-Back"]) - 1; h = n // 2; pior = 0.0
for base in ("Upper Leg Front-Back", "Upper Leg In-Out", "Lower Leg Stretch", "Foot Up-Down", "Toes Up-Down"):
    L = [v for t, v in c["Left " + base]][:n]; R = [v for t, v in c["Right " + base]][:n]
    Rs = R[h:] + R[:h]
    d = max(abs(a - b) for a, b in zip(L, Rs)); pior = max(pior, d)
    print("%-22s E[%+.2f %+.2f] D[%+.2f %+.2f] maior diferença E × D(meia passada) %.3f" % (base, min(L), max(L), min(R), max(R), d))
print("SIMETRIA", "OK" if pior <= lim else "FALHOU", "(%.3f, limite %.3f)" % (pior, lim))
print("SIMETRIA_ANIM=" + ("OK" if pior <= lim else "FALHOU"))
sys.exit(0 if pior <= lim else 1)
