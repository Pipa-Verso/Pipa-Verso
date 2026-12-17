# -*- coding: utf-8 -*-
# T26 b18 rev7/rev8: FOLGA NO POUSO POR TRECHO (osso) nos casos em que a borda mais próxima ficou a mais de 8 mm no último quadro.
# Para cada osso: distância do vértice dele mais próximo da superfície (mm), altura do osso, quanto andou nos últimos 30 quadros.
# Responde: a fita está apoiada em outro ponto (algum trecho <= 8 mm) ou parada no ar?   Uso: python sim_fita9.py [quadros]
import sys, os, numpy as np
sys.dont_write_bytecode = True
QUADROS = int(sys.argv[1]) if len(sys.argv) > 1 else 240
sys.argv = [sys.argv[0], "nada"]
import sim_fita8 as M
from geo import *
S = M.S; F7 = M.F7; G = M.G; rz = M.rz; CHAO = M.CHAO; R = S.reta


def folgas(g, caixas):
    out = np.full(F7.NB, np.nan)
    for k in range(1, F7.NB):
        if G[k] is None: continue
        W = S.pele(g.p, g.R, G[k]["K"], G[k]["W"], G[k]["L"]); d = np.inf
        for mn, mx in caixas:
            d = min(d, float(np.linalg.norm(np.maximum(np.maximum(np.array(mn, float) - W, W - np.array(mx, float)), 0), axis=1).min()))
        out[k] = d
    return out


def caso(nome, caixas, inicio):
    cena = Cena(caixas); g = M.nova(cena, inicio()); hist = []; par = []; pior = 0.0; QS = []
    for q in range(QUADROS):
        v0 = g.nvolta + g.ndorme; g.quadro(1 / 60.); par.append(g.nvolta + g.ndorme > v0); hist.append(g.p.copy()); QS.append(g.tq)
        if not g.oculta: pior = max(pior, g.medir()[0])
    f = folgas(g, caixas) * 1000; and30 = np.linalg.norm(hist[-1] - hist[-31], axis=1) * 1000; and1 = np.linalg.norm(hist[-1] - hist[-2], axis=1) * 1000
    ok = np.where(f <= 8)[0]
    print("%s — %d quadros; penetração (todos os quadros) %.2f mm; parados nos últimos 60 quadros: %d; borda mais próxima %.1f mm; trechos com folga <= 8 mm: %d de %d %s"
          % (nome, QUADROS, pior, int(np.sum(par[-60:])), np.nanmin(f), len(ok), int(np.sum(~np.isnan(f))), list(ok)), flush=True)
    print("   osso:            " + " ".join("%5d" % k for k in range(1, F7.NB)))
    print("   folga (mm):      " + " ".join("%5.0f" % f[k] if not np.isnan(f[k]) else "    -" for k in range(1, F7.NB)))
    print("   altura osso (mm):" + " ".join("%5.0f" % (g.p[k, 1] * 1000) for k in range(1, F7.NB)))
    print("   andou em 0,5 s:  " + " ".join("%5.0f" % and30[k] for k in range(1, F7.NB)))
    print("   dormindo (1=sim): " + " ".join("%5d" % int(g.dorm[k]) for k in range(1, F7.NB)) + "   | ossos pulados por estarem na mesma pose provada: %d; voltas de osso dormindo ao lugar: %d; consultas por quadro (últimos 60): média %.0f" % (g.nigual, g.nsono, np.mean(QS[-60:])))
    print("   fino (1=sim):     " + " ".join("%5d" % int(g.fino[k]) for k in range(1, F7.NB)) + "   | PROMO=%s NATIVO=%s" % (os.environ.get("PROMO", "0"), os.environ.get("NATIVO", "4")))
    print("   andou no último: " + " ".join("%5.1f" % and1[k] for k in range(1, F7.NB)), flush=True)


print("FOLGA NO POUSO POR TRECHO (LARGO=%s CL=%s TETO=%s RCFINO=%s LISTA=%s; raio de colisão dos ossos %.0f a %.0f mm)" % (os.environ.get("LARGO", "0"), os.environ.get("CL", "0.01"), os.environ.get("TETO", "220"), os.environ.get("RCFINO", "0"), os.environ.get("LISTA", "0"), (min(S.RCK[1:].min(), F7.RCFINO) if F7.RCFINO > 0 else S.RCK[1:].min()) * 1000, (min(S.RCK[1:].max(), F7.RCFINO) if F7.RCFINO > 0 else S.RCK[1:].max()) * 1000))
print("DORME=%s WAKE=%s QUIETO=%s" % (os.environ.get("DORME", "0"), os.environ.get("WAKE", "0.003"), os.environ.get("QUIETO", "0.003")))
caso("patamar, fita esticada (chão plano)", [CHAO], R((0, 0, 1)))
caso("w1_M-45: patamar, fita dobrada", [CHAO], R((0.5, 0.6, -0.6)))
for H in (0.06, 0.10):
    sobe = [CHAO] + [((-BIG, -BIG, rz[2] + 0.35 + 0.30 * i), (BIG, H * (i + 1), BIG)) for i in range(4)]
    caso("patamares %d cm subindo, reto" % (H * 100), sobe, R((0, 0.4, 1)))
    caso("patamares %d cm subindo, diagonal" % (H * 100), sobe, R((0.85, 0.4, 0.55)))
L = 0.25
caso("fresta 25 cm entre 2 muros de 30 cm, cai nela", [CHAO, ((-BIG, -BIG, rz[2] + 0.3), (rz[0] - L / 2, 0.30, BIG)), ((rz[0] + L / 2, -BIG, rz[2] + 0.3), (BIG, 0.30, BIG))], R((0, 0.75, 1)))
print("FIM")
