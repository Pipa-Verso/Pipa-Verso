# -*- coding: utf-8 -*-
"""P04 13b (25/11, ordem do coordenador): reprodução FORA do Unity da cadeira com os despejos de hoje (medidas/sentado_v5e_cadeira_*_q*.json).
Para cada quadro: a pelve (vértices de quadril/coxa a ≤ 12 cm do osso do quadril) contra o TAMPO da cadeira medido sob cada vértice
(face com normal para cima, janela de 15 cm acima e 30 cm abaixo — a janela antiga de 5 cm dava "−50 mm" sempre), e a subida s que põe a
pelve a 0…+8 mm do tampo. Depois aplica s ao corpo inteiro e conta vértices dentro (casca da cadeira). Compara s com a elevação que o corpo
TINHA (pes.elevacao do despejo) e com o ajuste dos pés (pes.ajuste): s_total = elevação aplicada + s é a elevação de que o corpo precisa;
se o ajuste dos pés (negativo) não fosse somado, a falta seria s + ajuste.
Imprime MEDIU n quadros e, por quadro, PASSA se depois da subida a pelve fica a 0…8 mm e 0 vértices dentro.
Uso: python -I repro_13b.py [fase=v5e]"""
import sys, glob, os, re, importlib.util
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("an", os.path.join(AQUI, "analisa_sentado.py")); an = importlib.util.module_from_spec(spec); spec.loader.exec_module(an)
fase = sys.argv[1] if len(sys.argv) > 1 else "v5e"
def num(txt, k):
    m = re.search(k + r"=(-?[0-9.]+)", txt); return float(m.group(1)) if m else float("nan")
n = 0; ok = 0
vistos = set()
for arq in sorted(glob.glob(os.path.join(AQUI, "..", "medidas", f"sentado_{fase}_cadeira_*_q*.json"))):
    corpo = re.sub(r"_q[0-9]+_", "_", os.path.basename(arq))[:-12]
    if os.environ.get("BUSCA_H") == "1" and corpo in vistos: continue
    vistos.add(corpo)
    d, P, R, A, AT = an.ler(arq)
    if len(A) == 0: continue
    g = an.FaceDeTras(A, AT); q = np.array(d["quadril"], float)
    # altura do ASSENTO desta cadeira: a faixa de faces para cima com mais área entre 0,35 e 0,55 m acima da base (nunca braço/encosto)
    a_, b_, c_ = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]; nn = np.cross(b_ - a_, c_ - a_); area = np.linalg.norm(nn, axis=1) / 2; cy = (a_[:, 1] + b_[:, 1] + c_[:, 1]) / 3 - A[:, 1].min()
    up = (nn[:, 1] > 0) & (nn[:, 1] > 0.7 * np.linalg.norm(nn, axis=1)) & (cy > 0.35) & (cy < 0.55)
    hist = {}
    for y, ar in zip(np.round(cy[up], 2), area[up]): hist[y] = hist.get(y, 0) + ar
    assento = A[:, 1].min() + max(hist, key=hist.get) if hist else float("nan")
    tampo = lambda X: np.where(np.abs(g.par.topo_abaixo(X + np.array([0, 0.40, 0])) - assento) < 0.03, g.par.topo_abaixo(X + np.array([0, 0.40, 0])), np.nan)
    hz = np.hypot(P[:, 0] - q[0], P[:, 2] - q[2]); pel = (hz < 0.12) & np.isin(R, ["quadril", "coxa"]) & (P[:, 1] < q[1] + 0.05)
    W = P[pel]; t = tampo(W); okt = np.isfinite(t)
    if okt.sum() < 8 and os.environ.get("BUSCA_H") != "1": print(os.path.basename(arq)[20:70], "pelve sem tampo embaixo"); continue
    if os.environ.get("BUSCA_H") != "1": n += 1
    gap = float(np.min(W[okt][:, 1] - t[okt]))            # < 0 = afundado
    if os.environ.get("BUSCA_H") == "1":
        fw = np.array(d["frente"], float); fw[1] = 0; fw /= np.linalg.norm(fw); lat = np.cross([0, 1, 0], fw)
        perto0 = lambda X: np.all((X >= A.min(0) - 0.05) & (X <= A.max(0) + np.array([0.05, 0.10, 0.05])), axis=1)
        melhor = None
        cands = sorted([(f, l) for f in np.arange(-0.30, 0.301, 0.05) for l in (-0.10, -0.05, 0.0, 0.05, 0.10)], key=lambda x: abs(x[0]) + abs(x[1]))
        for f, l in cands:
            if True:
                h = fw * f + lat * l; Wh = W + h; th = tampo(Wh); okh = np.isfinite(th)
                if okh.sum() < 0.8 * len(W): continue          # a pelve tem de estar SOBRE o tampo
                sh = max(-0.04, -float(np.min(Wh[okh][:, 1] - th[okh]))) + 0.001
                Q = P + h + np.array([0, sh, 0]); pq = perto0(Q); nd = int(g.dentro(Q[pq]).sum())
                g2 = float(np.min((Wh + np.array([0, sh, 0]))[okh][:, 1] - th[okh])) * 1000
                cand = (nd, abs(f) + abs(l), f, l, sh, g2)
                if melhor is None or cand[:2] < melhor[:2]: melhor = cand
                if nd == 0 and 0 <= g2 <= 8: break       # a menor mudança que zera
        nd, _, f, l, sh, g2 = melhor; R0 = R[perto0(P + fw * f + lat * l + np.array([0, sh, 0]))]
        el = num(d["pes"], "elevacao"); n += 1; passa = nd == 0 and 0 <= g2 <= 8; ok += passa
        print(f"{os.path.basename(arq)[20:62]}: assento {assento - A[:, 1].min():.3f} | mover frente {f*100:+.0f} cm, lado {l*100:+.0f} cm, subir {sh*100:+.1f} cm "
              f"(elevação tinha {el*100:.1f}) -> pelve {g2:+.1f} mm, {nd} dentro | {'PASSA' if passa else 'FALHA'}")
        continue
    s = max(0.0, -gap) + 0.001                            # sobe até 1 mm acima
    perto = np.all((P >= A.min(0) - 0.05) & (P <= A.max(0) + np.array([0.05, 0.10, 0.05])), axis=1)
    antes = int(g.dentro(P[perto]).sum()); Q = P + np.array([0, s, 0]); perto2 = np.all((Q >= A.min(0) - 0.05) & (Q <= A.max(0) + np.array([0.05, 0.10, 0.05])), axis=1)
    den = g.dentro(Q[perto2]); depois = int(den.sum()); R2 = R[perto2]
    regs = {str(r): int((den & (R2 == r)).sum()) for r in np.unique(R2) if (den & (R2 == r)).sum()}
    W2 = W + np.array([0, s, 0]); t2 = tampo(W2); ok2 = np.isfinite(t2)
    gap2 = float(np.min(W2[ok2][:, 1] - t2[ok2])) * 1000
    el = num(d["pes"], "elevacao"); aj = num(d["pes"], "ajuste")
    passa = depois == 0 and 0 <= gap2 <= 8; ok += passa
    print(f"{os.path.basename(arq)[20:62]}: assento {assento - A[:, 1].min():.3f} m | pelve {gap*1000:+.0f} mm, {antes} dentro | sobe {s*100:.1f} cm -> pelve {gap2:+.1f} mm, {depois} dentro {regs or ''} | "
          f"elevação tinha {el*100:.1f} cm, ajuste dos pés {aj*100:+.1f} cm | precisa {el*100 + s*100:.1f} cm (sem o ajuste: falta {s*100 + aj*100:+.1f}) | {'PASSA' if passa else 'FALHA'}")
print(f"MEDIU {n} quadros | passam depois da subida: {ok}/{n}")
if n == 0: print("ABORTA: 0 quadros"); sys.exit(2)
