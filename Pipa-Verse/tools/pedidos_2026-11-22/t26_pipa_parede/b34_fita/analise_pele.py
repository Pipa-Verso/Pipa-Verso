# -*- coding: utf-8 -*-
# T26 b34 — analise_pele.py: o que é a pele de cada malha da cauda (linha x laços), por osso, em mm no mundo (escala do osso).
# Só lê a coleta. Uso: python analise_pele.py [coleta]
import io, os, sys, math
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
COL = sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "..", "..", "rodada_b33_resultados", "b33c_b32_coleta.txt")
pele = {}; ordem = []; ossos = {}
for l in io.open(COL, encoding="utf-8", errors="replace"):
    c = l.rstrip("\r\n").split(";")
    if c[0] == "PELE": ordem.append(c[1])
    elif c[0] == "V":
        n = int(c[3]); inf = [(int(c[4 + 5 * j]), float(c[5 + 5 * j]), tuple(float(x) for x in c[6 + 5 * j:9 + 5 * j])) for j in range(n)]
        pele.setdefault(c[1], []).append(inf)
    elif c[0] == "OSSO" and c[1] == "w1_M45":
        ossos.setdefault(int(c[2]), {})[int(c[3])] = (c[4], [float(x) for x in c[5:15]])
ESC = 2.1382
for si, nome in enumerate(ordem):
    vs = pele[nome]; os_ = ossos.get(si, {})
    print("\nMALHA %d %s: %d vértices; ossos: %s" % (si, nome, len(vs), " ".join("%d=%s" % (b, o[0]) for b, o in sorted(os_.items())[:4]) + " ..."))
    por = {}
    for inf in vs:
        b, w, d = max(inf, key=lambda x: x[1]); por.setdefault(b, []).append((w, d, len(inf)))
    print("  osso nome    nV  pesoDomMin  eixoY(mm) min..max | raio máx(mm) | espessura no melhor plano (mm) | ângulo do plano(°) | nV raio>5mm, peso mín deles")
    for b in sorted(por):
        a = np.array([d for w, d, n in por[b]]) * ESC * 1000.0; ws = np.array([w for w, d, n in por[b]])
        r = np.hypot(a[:, 0], a[:, 2]); longe = r > 5.0
        best = (1e9, 0)
        for g in range(0, 180, 5):
            t = math.radians(g); h = a[:, 0] * math.cos(t) + a[:, 2] * math.sin(t); e = h.max() - h.min()
            if e < best[0]: best = (e, g)
        print("  %3d %-7s %4d   %.2f      %7.1f..%6.1f | %7.1f | %7.1f | %3d | %4d %s" % (b, os_.get(b, ("?",))[0], len(a), ws.min(), a[:, 1].min(), a[:, 1].max(), r.max(), best[0], best[1], int(longe.sum()), ("%.2f" % ws[longe].min()) if longe.any() else "-"))
# eixo da corrente no espaço do osso: q_k^-1 (p_k+1 - p_k)
def qrot(q, v):
    u = np.array(q[:3]); t = 2.0 * np.cross(u, v); return v + q[3] * t + np.cross(u, t)
o0 = ossos[0]; print("\nEIXO da corrente no espaço do osso (caso w1_M45, malha 0): q^-1·(p[k+1]-p[k]), em mm do mundo")
for b in sorted(o0)[1:8]:
    if b + 1 not in o0: continue
    p = np.array(o0[b][1][0:3]); q = o0[b][1][3:7]; pn = np.array(o0[b + 1][1][0:3]); qi = (-q[0], -q[1], -q[2], q[3])
    print("  %s -> %s: %s  comprimento %.1f mm" % (o0[b][0], o0[b + 1][0], np.round(qrot(qi, pn - p) * 1000.0, 1), np.linalg.norm(pn - p) * 1000.0))
