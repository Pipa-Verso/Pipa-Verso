# -*- coding: utf-8 -*-
"""P04_V5d: julga o DESLIZAR pelo CSV por quadro (medidas/pe_quadro_<fase>.csv): por NPC, cada apoio (pé mais baixo constante, ≥ 0,12 s, corpo
andando > 0,2 m/s) e o escorregar do pé de apoio = soma do deslocamento horizontal dele no apoio. Critério: ≤ 2 cm por pisada.
Uso: python -I julga_deslizar.py <fase>"""
import sys, os, csv, math, collections, statistics as st
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__)); fase = sys.argv[1]
rows = list(csv.DictReader(open(os.path.join(AQUI, "..", "medidas", f"pe_quadro_{fase}.csv"), encoding="utf-8"), delimiter=";"))
por = collections.defaultdict(list)
for r in rows: por[r["nome"]].append(r)
f = lambda r, k: float(r[k]); total = 0; ruins = 0; SALTO = 0.30; descartadas = 0
for n, rs in por.items():
    apo = []; cur = None; sl = 0; t0 = 0; vs = []; prev = None; pr = None; salto = False; desc = 0
    for r in rs:
        ap = 'E' if f(r, "peE_y") <= f(r, "peD_y") else 'D'; p = (f(r, "pe%s_x" % ap), f(r, "pe%s_z" % ap))
        if pr is not None:
            dt = f(r, "t") - f(pr, "t"); v = math.hypot(f(r, "raiz_x") - f(pr, "raiz_x"), f(r, "raiz_z") - f(pr, "raiz_z")) / dt if dt > 0 else 0
        else: v = 0
        if pr is not None:
            dr = math.hypot(f(r, "raiz_x") - f(pr, "raiz_x"), f(r, "raiz_z") - f(pr, "raiz_z"))
            dp = max(math.hypot(f(r, "pe%s_x" % k) - f(pr, "pe%s_x" % k), f(r, "pe%s_z" % k) - f(pr, "pe%s_z" % k)) for k in "ED")
            if dr > SALTO or dp > SALTO: salto = True
        if ap != cur:
            if cur and f(pr, "t") - t0 >= 0.12 and vs and st.mean(vs) > 0.2:
                if salto: desc += 1
                else: apo.append(sl)
            cur = ap; sl = 0; t0 = f(r, "t"); vs = []; prev = p; salto = False
        else:
            sl += math.hypot(p[0] - prev[0], p[1] - prev[1]); prev = p; vs.append(v)
        pr = r
    descartadas += desc; total += len(apo); ruins += sum(1 for a in apo if a > 0.02)
    print(f"{n}: {len(apo)} pisadas andando | escorregar mediano {st.median(apo)*100 if apo else float('nan'):.1f} cm, máx {max(apo)*100 if apo else float('nan'):.1f} cm, > 2 cm: {sum(1 for a in apo if a > 0.02)} | descartadas por salto > 0,3 m num quadro: {desc}")
print(f"MEDIU {total} pisadas ({len(por)} NPCs) | > 2 cm: {ruins} | descartadas por salto: {descartadas}")
if total < 8: print("ABORTA: menos de 8 pisadas julgáveis (NPC não andou / não achado)"); sys.exit(2)
