# -*- coding: utf-8 -*-
"""P04 V5e: julga o BANCO como está NO JOGO (sem simular subida): por despejo medidas/sentado_<fase>_*q*.json (p04_dump_sentado com o filtro do banco),
vértices do corpo dentro do banco (malha fechada, paridade) por região, pelve (≤ 12 cm do quadril, abaixo dele + 5 cm) × tampo sob ela em mm, e a
mão: vértices de mão/antebraço dentro e a menor distância da palma ao tampo (contato ≤ 8 mm quando apoiada). Aborta o quadro com motivo: sem malha do
banco; clipe_real ≠ sentado; pelve sem tampo embaixo (o corpo não está sobre o banco). PASSA: 0 dentro e pelve 0–8 mm. Imprime MEDIU n antes do veredito.
Uso: python -I julga_banco.py <fase> [<banco>]"""
import sys, glob, os, importlib.util
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("an", os.path.join(AQUI, "analisa_sentado.py")); an = importlib.util.module_from_spec(spec); spec.loader.exec_module(an)
fase = sys.argv[1]; filtro = sys.argv[2] if len(sys.argv) > 2 else ""
arqs = [a for a in sorted(glob.glob(os.path.join(AQUI, "..", "medidas", f"sentado_{fase}_*q*.json"))) if filtro in os.path.basename(a)]
n = 0; passa = 0; linhas = []
for arq in arqs:
    nome = os.path.basename(arq)[8:70]
    d, P, R, A, AT = an.ler(arq)
    if d.get("tipo") == "cadeira": continue
    if len(A) == 0: linhas.append(f"{nome}: ABORTA este quadro: despejo SEM a malha do banco"); continue
    cr = str(d.get("clipe_real", "")).split("|")[0]
    if cr and not cr.startswith("sentad"): linhas.append(f"{nome}: ABORTA este quadro: clipe_real = {cr} (não está sentado)"); continue
    lr = str(d.get("lugar_real", ""))
    if filtro and lr and lr != "-" and not lr.startswith(filtro): linhas.append(f"{nome}: ABORTA este quadro: o NPC está em {lr}, não em {filtro}"); continue
    g = an.Paridade(A, AT); q = np.array(d["quadril"], float)
    lo, hi = A.min(0) - 0.10, A.max(0) + np.array([0.10, 0.15, 0.10]); m = np.all((P >= lo) & (P <= hi), axis=1); Q, RQ = P[m], R[m]
    den = g.dentro(Q); regs = {str(r): int((den & (RQ == r)).sum()) for r in np.unique(RQ) if (den & (RQ == r)).sum()}
    hz = np.hypot(P[:, 0] - q[0], P[:, 2] - q[2]); pel = (hz < 0.12) & (P[:, 1] < q[1] + 0.05) & np.isin(R, ["quadril", "coxa"])
    # 25/11 (P04): tampo = faixa de faces para cima com mais área a 0,35–0,65 m acima da base do banco (a janela de 5 cm dava −49/−50 mm)
    a_, b_, c_ = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]; nn = np.cross(b_ - a_, c_ - a_); area = np.linalg.norm(nn, axis=1) / 2; cy = (a_[:, 1] + b_[:, 1] + c_[:, 1]) / 3 - A[:, 1].min()
    up = (nn[:, 1] > 0.7 * np.linalg.norm(nn, axis=1)) & (cy > 0.35) & (cy < 0.65); hist = {}
    for y, ar in zip(np.round(cy[up], 2), area[up]): hist[y] = hist.get(y, 0) + ar
    assento = A[:, 1].min() + max(hist, key=hist.get) if hist else float("nan")
    W = P[pel]; t = g.topo_abaixo(W + np.array([0, 0.40, 0])); ok = np.isfinite(t) & (np.abs(t - assento) < 0.03)
    if ok.sum() < 8: linhas.append(f"{nome}: ABORTA este quadro: pelve sem tampo embaixo ({int(ok.sum())} pontos) — o corpo não está sobre o banco"); continue
    gap = float(np.min(W[ok][:, 1] - t[ok])) * 1000
    mao = np.isin(RQ, ["mao"]); tm = g.topo_abaixo(Q[mao] + np.array([0, 0.02, 0])) if mao.any() else np.array([])
    okm = np.isfinite(tm) & (tm > Q[mao][:, 1] - 0.10) if mao.any() else np.array([], bool)
    palma = float(np.min(Q[mao][okm][:, 1] - tm[okm])) * 1000 if okm.any() else float("nan")
    n += 1; bom = int(den.sum()) == 0 and 0 <= gap <= 8; passa += bom
    linhas.append(f"{nome}: {int(den.sum())} vért dentro {regs or ''} | pelve {gap:+.1f} mm | mão ao tampo {palma:+.0f} mm | {'PASSA' if bom else 'FALHA'}")
print(f"MEDIU {n} quadros")
for l in linhas: print(l)
if n == 0: print("ABORTA: 0 quadros julgáveis"); sys.exit(2)
print(f"VEREDITO: {passa}/{n} quadros passam")
