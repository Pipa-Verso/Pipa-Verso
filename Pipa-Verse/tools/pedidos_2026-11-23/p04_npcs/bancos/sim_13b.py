# -*- coding: utf-8 -*-
"""P04 patch 13b: ensaio FORA do Unity do algoritmo de CadeiraConferida.Conferir + Morador (as mesmas regras, em Python) nos despejos
da cadeira (medidas/sentado_<fase>_cadeira_*_q*.json): (c) o ajuste negativo dos pés sai (o corpo sobe −ajuste); depois até 8 conferências:
pelve fora do tampo (< 80 % com tampo) -> +5 cm à frente; pelve fora de 0…+8 mm -> sobe −menor+1 mm; pelve certa e algo dentro -> +5 cm à
frente; limites: frente 0…0,25 m, subida −0,10…+0,30 m. PASSA = no fim 0 vértices dentro e pelve 0…+8 mm. Imprime MEDIU n.
Uso: python -I sim_13b.py [fase=v5e]"""
import sys, glob, os, re, importlib.util
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("an", os.path.join(AQUI, "analisa_sentado.py")); an = importlib.util.module_from_spec(spec); spec.loader.exec_module(an)
fase = sys.argv[1] if len(sys.argv) > 1 else "v5e"
def num(txt, k):
    m = re.search(k + r"=(-?[0-9.]+)", txt); return float(m.group(1)) if m else 0.0
n = ok = 0
for arq in sorted(glob.glob(os.path.join(AQUI, "..", "medidas", f"sentado_{fase}_cadeira_*_q*.json"))):
    d, P, R, A, AT = an.ler(arq)
    if len(A) == 0: continue
    n += 1; g = an.FaceDeTras(A, AT); q = np.array(d["quadril"], float)
    a_, b_, c_ = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]; nn = np.cross(b_ - a_, c_ - a_); area = np.linalg.norm(nn, axis=1) / 2
    h = A[:, 1].max() - A[:, 1].min(); cy = (a_[:, 1] + b_[:, 1] + c_[:, 1]) / 3 - A[:, 1].min()
    up = (nn[:, 1] > 0.7 * np.linalg.norm(nn, axis=1)) & (cy > 0.35 * h) & (cy < 0.55 * h); hist = {}
    for y, ar in zip(np.round(cy[up], 2), area[up]): hist[y] = hist.get(y, 0) + ar
    assento = A[:, 1].min() + max(hist, key=hist.get)
    fw = np.array(d["frente"], float); fw[1] = 0; fw /= np.linalg.norm(fw)
    hz = np.hypot(P[:, 0] - q[0], P[:, 2] - q[2]); pel = (hz < 0.12) & np.isin(R, ["quadril", "coxa"]) & (P[:, 1] < q[1] + 0.05)
    perto = lambda X: np.all((X >= A.min(0) - 0.05) & (X <= A.max(0) + np.array([0.05, 0.10, 0.05])), axis=1)
    aj = num(d["pes"], "ajuste"); sub = max(0.0, -aj) if aj < 0 else 0.0     # (c)
    fre = 0.0; sub_c = 0.0; passos = []
    for it in range(8):
        h3 = fw * fre + np.array([0, sub + sub_c, 0]); Q = P + h3; W = Q[pel]
        t = g.par.topo_abaixo(W + np.array([0, 0.40, 0])); okt = np.isfinite(t) & (np.abs(t - assento) < 0.03)
        dentro = int(g.dentro(Q[perto(Q)]).sum())
        if okt.sum() < 0.8 * len(W): cf, cs, menor = 0.05, 0.0, float("nan")
        else:
            menor = float(np.min(W[okt][:, 1] - t[okt])); cf = 0.0; cs = 0.0
            if menor < 0 or menor > 0.008: cs = -menor + 0.001
            elif dentro > 0: cf = 0.05
        passos.append(f"{it+1}:{'' if np.isnan(menor) else f'{menor*1000:+.0f}mm'}/{dentro}")
        if abs(cs) < 1e-4 and cf <= 0: break
        sub_c = float(np.clip(sub_c + cs, -0.10, 0.30)); fre = float(np.clip(fre + cf, 0.0, 0.25))
    final_ok = not np.isnan(menor) and 0 <= menor <= 0.008 and dentro == 0; ok += final_ok
    print(f"{os.path.basename(arq)[20:62]}: ajuste {aj*100:+.1f} cm -> (c) +{sub*100:.1f} | frente {fre*100:.0f} cm, subida conferida {sub_c*100:+.1f} cm | "
          f"fim: pelve {menor*1000:+.1f} mm, {dentro} dentro | passos {' '.join(passos)} | {'PASSA' if final_ok else 'FALHA'}")
print(f"MEDIU {n} quadros | PASSAM {ok}/{n}")
