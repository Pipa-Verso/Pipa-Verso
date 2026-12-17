# -*- coding: utf-8 -*-
"""P04: depura um tipo de banco da prova (por que sobra vértice dentro): dentro por frente, e onde ficam os pontos dentro."""
import sys, math, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prova_bancos as PB

nome = sys.argv[1] if len(sys.argv) > 1 else "Banco_bosque_02"
d = np.load(os.path.join(PB.AQUI, "malhas", nome + ".npz")); P, T = d["P"], d["T"]
g = PB.Grade(P, T); mn, mx = P.min(0), P.max(0); chao = mn[1]; cen = (mn + mx) / 2
emX = (mx[0] - mn[0]) >= (mx[2] - mn[2])
def alt(sv):
    x, z = (cen[0], sv) if emX else (sv, cen[2]); v, t = g.consultar((x, chao + 3, z)); return t - chao
s0, s1 = ((mn[2], mx[2]) if emX else (mn[0], mx[0]))
print("perfil (s, altura do topo):", [(round(s0 + k * 0.02 - cen[2 if emX else 0], 2), round(alt(s0 + k * 0.02), 3)) for k in range(int((s1 - s0) / 0.02) + 1)])
perf = [(s0 + k * 0.01, alt(s0 + k * 0.01)) for k in range(int((s1 - s0) / 0.01) + 1)]
enc = [sv for sv, h in perf if h > 0.65]; ass = [sv for sv, h in perf if 0.25 <= h <= 0.62]
# encosto = o mais alto; a frente é o lado do assento oposto a ele (sem encosto: lado +)
frente_pos = (sum(enc) / len(enc) > sum(ass) / len(ass)) if enc and ass else False
F = np.array([0, 0, -1.0]) if (emX and frente_pos) else np.array([0, 0, 1.0]) if emX else (np.array([-1.0, 0, 0]) if frente_pos else np.array([1.0, 0, 0]))
lugar = np.array([cen[0], chao, cen[2]]) + F * 0.05
yaw = math.atan2(F[0], F[2]); R = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
L = lambda p, s, fr: lugar + R @ (np.array(p) + np.array([0, s, fr]))
pts, hip, jy = PB.corpo(0.85, F)
faixa = pts[(pts[:, 1] >= jy - 0.09) & (pts[:, 1] <= hip[1] + 0.6)]
for fr in (-0.05, 0, 0.05, 0.10, 0.15, 0.20, 0.25):
    for s in (0.08, 0.10, 0.12, 0.14):
        dentro = [p for p in faixa if g.dentro(L(p, s, fr))]
        onde = {}
        for p in dentro:
            k = "costas" if p[1] > hip[1] + 0.08 else ("coxa" if p[2] > 0.08 else "bumbum")
            onde[k] = onde.get(k, 0) + 1
        print(f"frente {fr:+.2f} subida {s:.2f}: dentro {len(dentro)} {onde}")
