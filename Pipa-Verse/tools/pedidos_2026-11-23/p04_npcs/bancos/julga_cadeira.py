# -*- coding: utf-8 -*-
"""P04_V5d: julga a CADEIRA por despejo (medidas/sentado_<fase>_cadeira_<corpo>_q*.json): vértices do corpo dentro da cadeira (face de trás — malha
aberta — inclui assento E braços), pelve (≤ 12 cm do osso do quadril) × tampo sob ela em mm, quadril no assento (não na ponta: distância do quadril à
borda da frente da cadeira). Uso: python -I julga_cadeira.py <fase>"""
import sys, glob, os, importlib.util
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("an", os.path.join(AQUI, "analisa_sentado.py")); an = importlib.util.module_from_spec(spec); spec.loader.exec_module(an)
fase = sys.argv[1]; n = 0
arqs = sorted(glob.glob(os.path.join(AQUI, "..", "medidas", f"sentado_{fase}_cadeira_*_q*.json"))) or sorted(glob.glob(os.path.join(AQUI, "..", "medidas", f"sentado_{fase}_q*.json")))   # V5c: sentado_antes_cadeiraR_q*
for arq in arqs:
    d, P, R, A, AT = an.ler(arq)
    if len(A) == 0: print(os.path.basename(arq), "ABORTA este quadro: despejo SEM a malha da cadeira"); continue
    # 25/11 (P04): o corpo tem de estar SENTADO de verdade — clipe REAL (nomeReal), não o nome pedido; despejo antigo sem o campo não julga a pose
    cr = str(d.get("clipe_real", "")).split("|")[0]
    if cr and not (cr.startswith("sentad") or cr.startswith("cadeira_sentad")): print(os.path.basename(arq)[8:60], f"ABORTA este quadro: clipe_real = {cr} (não está sentado)"); continue
    if not cr: print(os.path.basename(arq)[8:60], "aviso: despejo sem clipe_real (antigo) — a pose não foi conferida")
    # final7: o rótulo do clipe fica "sentado" no levantar/de_pe; só julga a fase REAL do Morador (seatPhase) = "sentado" (o resto é medido à parte)
    fs = str(d.get("fase", ""))
    if fs and fs != "sentado": print(os.path.basename(arq)[8:60], f"EM PÉ/TRANSIÇÃO (seatPhase={fs}): {d.get('nome')} — julgado à parte (pernas × cadeira)"); continue
    n += 1; g = an.FaceDeTras(A, AT); q = np.array(d["quadril"], float); fw = np.array(d["frente"], float); fw[1] = 0; fw /= np.linalg.norm(fw)
    lo, hi = A.min(0) - 0.05, A.max(0) + np.array([0.05, 0.10, 0.05]); m = np.all((P >= lo) & (P <= hi), axis=1); den = g.dentro(P[m]); Rm = R[m]
    regs = {str(r): int((den & (Rm == r)).sum()) for r in np.unique(Rm) if (den & (Rm == r)).sum()}
    hz = np.hypot(P[:, 0] - q[0], P[:, 2] - q[2]); W = P[(hz < 0.12) & (P[:, 1] < q[1] + 0.05)]
    # 25/11 (P04): o TAMPO é o assento desta cadeira (faixa de faces para cima com mais área a 0,35–0,55 m da base) — a janela antiga de 5 cm
    # dava sempre −49/−50 mm (limite da janela, não medida) e uma janela larga pegava braço/encosto
    a_, b_, c_ = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]; nn = np.cross(b_ - a_, c_ - a_); area = np.linalg.norm(nn, axis=1) / 2; cy = (a_[:, 1] + b_[:, 1] + c_[:, 1]) / 3 - A[:, 1].min()
    up = (nn[:, 1] > 0.7 * np.linalg.norm(nn, axis=1)) & (cy > 0.35) & (cy < 0.55); hist = {}
    for y, ar in zip(np.round(cy[up], 2), area[up]): hist[y] = hist.get(y, 0) + ar
    assento = A[:, 1].min() + max(hist, key=hist.get) if hist else float("nan")
    t = g.par.topo_abaixo(W + np.array([0, 0.40, 0])); ok = np.isfinite(t) & (np.abs(t - assento) < 0.03); gap = float(np.min(W[ok][:, 1] - t[ok])) * 1000 if ok.any() else float("nan")
    c = (A.min(0) + A.max(0)) / 2; borda = ((A - c) @ fw).max(); pq = (q - c) @ fw
    ok_tudo = int(den.sum()) == 0 and 0 <= gap <= 8 and (borda - pq) > 0.10
    print(f"{os.path.basename(arq)[8:60]}: {int(den.sum())} vért dentro {regs or ''} | pelve {gap:+.0f} mm do tampo | quadril a {(borda - pq)*100:.0f} cm da borda da frente | {'PASSA' if ok_tudo else 'FALHA'}")
print(f"MEDIU {n} quadros")
if n == 0: print("ABORTA: 0 quadros julgáveis"); sys.exit(2)
