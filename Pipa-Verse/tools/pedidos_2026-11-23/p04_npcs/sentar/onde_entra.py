# 26/11/2026 (P04 SENTAR): em que PECA do assento os vertices do corpo entram, e por quanto. Uso: python -I onde_entra.py <despejo.json> ...
# Para cada vertice dentro (juiz.julgar): altura sobre a base do assento, posicao ao longo da frente do NPC e a profundidade ate a face de cima
# mais proxima acima dele. Faixas: tampo = ate 6 cm acima/abaixo da altura do assento; acima disso = braco/encosto.
import sys, os, collections
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import juiz
for f in sys.argv[1:]:
    d, P, R, A, AT = juiz.carregar(f)
    fr = np.array(d["frente"], float); fr[1] = 0; fr /= np.linalg.norm(fr)
    raiz = np.array(d["raiz"], float); quad = np.array(d["quadril"], float)
    y0 = A[:, 1].min(); tri = juiz.tampo(A, AT); ya = float(np.mean([t[:, 1].mean() for t in tri])) if tri is not None else float("nan")
    din = juiz.julgar(P, A, AT); V = P[din]; reg = R[din]
    za = (A - raiz) @ fr; zq = float((quad - raiz) @ fr)
    alto = A[A[:, 1] > ya + 0.15]; zenc = float(((alto - raiz) @ fr).max()) if len(alto) else float("nan")
    print(os.path.basename(f)[8:60], "| assento", d.get("assento"), "| tampo a %.3f m da base | assento z %.2f..%.2f | quadril z %+.3f | frente do encosto z %+.3f -> quadril a %.0f mm do encosto" % (ya - y0, za.min(), za.max(), zq, zenc, (zq - zenc) * 1000))
    por = collections.Counter()
    for v, r in zip(V, reg):
        h = v[1] - ya
        peca = "tampo" if abs(h) <= 0.06 else ("acima do tampo (braco/encosto)" if h > 0.06 else "abaixo do tampo")
        por[(peca, str(r))] += 1
    for (peca, r), n in sorted(por.items(), key=lambda kv: -kv[1])[:10]:
        m = (reg == r)
        vv = V[m]; hh = vv[:, 1] - ya; zz = (vv - raiz) @ fr
        print("   %-32s %-10s %4d vert | altura sobre o tampo %+.0f..%+.0f mm | z %+.2f..%+.2f m" % (peca, r, n, hh.min() * 1000, hh.max() * 1000, zz.min(), zz.max()))
