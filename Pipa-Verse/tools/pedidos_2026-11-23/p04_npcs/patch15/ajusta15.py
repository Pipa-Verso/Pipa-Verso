# -*- coding: utf-8 -*-
"""P04 patch 15: calcula NAT_POR_HUMANSCALE da fase "antes" (medidas/pe_quadro_<fase>.csv com humanScale). Para cada apoio andando:
natural real do corpo = vel_raiz / (vel_clipe × fator_que_zera) ... = (dr−escorregar)/dt / vel_clipe; k = natural_real / humanScale.
Imprime MEDIU n apoios e k por NPC; aborta se < 8 apoios ou se k varia > 25% entre NPCs (aí humanScale não explica e o patch NÃO entra).
Uso: python -I ajusta15.py <fase>"""
import sys, os, csv, statistics as st
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__)); fase = sys.argv[1]
rows = list(csv.DictReader(open(os.path.join(AQUI, "..", "medidas", f"pe_quadro_{fase}.csv"), encoding="utf-8"), delimiter=";"))
if not rows or "humanScale" not in rows[0]: print("ABORTA: CSV sem humanScale (ferramenta antiga) ou vazio"); sys.exit(2)
f = lambda r, k: float(r[k]); ks = {}; n = 0
for nome in sorted(set(r["nome"] for r in rows)):
    rs = [r for r in rows if r["nome"] == nome]; cur = None; seg = []; kk = []
    def fecha():
        if len(seg) >= 3 and all(r["clipe"].startswith("andar") for r in seg):
            a, b = seg[0], seg[-1]; ap = cur; fx, fz = f(a, "frente_x"), f(a, "frente_z"); dt = f(b, "t") - f(a, "t")
            d = (f(b, "pe%s_x" % ap) - f(a, "pe%s_x" % ap)) * fx + (f(b, "pe%s_z" % ap) - f(a, "pe%s_z" % ap)) * fz
            dr = (f(b, "raiz_x") - f(a, "raiz_x")) * fx + (f(b, "raiz_z") - f(a, "raiz_z")) * fz
            vc = st.mean(f(r, "vel_clipe") for r in seg); hs = st.mean(f(r, "humanScale") for r in seg)
            if dt > 0.12 and dr > 0.1 and vc > 0 and hs > 0 and dr - d > 0.02: kk.append((dr - d) / dt / vc / hs)
    for r in rs:
        ap = 'E' if f(r, "peE_y") <= f(r, "peD_y") else 'D'
        if ap != cur: fecha(); cur = ap; seg = []
        seg.append(r)
    fecha()
    if kk: ks[nome] = st.median(kk); n += len(kk); print(f"{nome}: {len(kk)} apoios | k = {ks[nome]:.3f}")
print(f"MEDIU {n} apoios ({len(ks)} NPCs)")
if n < 8 or len(ks) < 2: print("ABORTA: medida insuficiente"); sys.exit(3)
v = list(ks.values()); disp = (max(v) - min(v)) / st.median(v)
if disp > 0.25: print(f"ABORTA: k varia {disp*100:.0f}% entre NPCs — humanScale não explica; patch 15 NÃO entra"); sys.exit(4)
print(f"NAT_POR_HUMANSCALE = {st.median(v):.4f}")
