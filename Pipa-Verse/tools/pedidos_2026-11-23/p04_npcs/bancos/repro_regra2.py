# -*- coding: utf-8 -*-
"""P04 (25/11/2026): REGRA DO BANCO com a pelve de verdade (malhas REAIS da V5c). Diferente do repro_regra.py (que juntava as mãos ao "bumbum"):
  - pés soltos (o ajuste dos pés medido no rastro sai do corpo); a elevação já aplicada também sai (a busca refaz);
  - bumbum = só a PELVE: vértices de peso dominante no osso do quadril (região "quadril" = HipsBind) e da raiz da coxa (região "coxa" a até 12 cm
    do osso do quadril na horizontal) — nunca mão/antebraço;
  - cada vértice da pelve precisa ter o TAMPO do assento embaixo (face de cima a ±3 cm da altura do assento do lugar) e o osso do quadril fica sobre o
    tampo (dentro da projeção do assento) -> nada de "sentar" saindo pela frente do banco;
  - subida = maior (tampo − vértice da pelve) + 1 mm, de −4 a +32 cm; avanço de −5 cm até o quadril chegar à borda;
  - vale com 0 vértices do corpo INTEIRO dentro do banco (mãos incluídas) e pelve a −2…+8 mm do tampo. Senão RECUSADO — e diz quem ficou dentro.
Uso: python -I repro_regra2.py     Saída: bancos/repro_regra2.txt"""
import sys, os, glob, csv, importlib.util
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__)); M = os.path.join(AQUI, "..", "medidas")
spec = importlib.util.spec_from_file_location("an", os.path.join(AQUI, "analisa_sentado.py")); an = importlib.util.module_from_spec(spec); spec.loader.exec_module(an)
ASSENTO = {"Banco_027r": 0.580, "Banco_passeio": 0.600, "Banco_alameda": 0.490}
TETO = 0.32
def rastro(tag):
    arq = os.path.join(M, f"rastro_antes_{tag}.csv"); rs = list(csv.DictReader(open(arq, encoding="utf-8"), delimiter=";")); r = rs[-1]
    aj = float(r["congelado"] if r["suspenso"] == "True" else r["ajuste"]); return aj, float(r["ElevacaoAplicada"])
def caso(arq, tag):
    d, P, R, A, AT = an.ler(arq); g = an.Paridade(A, AT); assento = ASSENTO[tag]
    aj, elev = rastro(tag); dy = np.array([0.0, -aj - elev, 0.0]); P = P + dy; q = np.array(d["quadril"], float) + dy
    fw = np.array(d["frente"], float); fw[1] = 0; fw /= np.linalg.norm(fw)
    hz = np.hypot(P[:, 0] - q[0], P[:, 2] - q[2])
    pelve = (R == "quadril") | ((R == "coxa") & (hz < 0.12))
    perto = np.all((P >= A.min(0) - 0.4) & (P <= A.max(0) + 0.6), axis=1)
    def tampo(W):
        t = g.topo_abaixo(W + np.array([0, 0.40, 0])); return np.where(np.isfinite(t) & (np.abs(t - assento) < 0.03), t, np.nan)
    melhor = None
    for k in range(0, 61):
        f = (1 if k % 2 == 1 else -1) * ((k + 1) // 2) * 0.01
        if f < -0.05 - 1e-6 or f > 0.30 + 1e-6: continue
        W = P[pelve] + fw * f; t = tampo(W)
        if np.isnan(t).mean() > 0.10: continue                        # pelve fora do assento (> 10 % sem tampo embaixo)
        qq = q + fw * f; tq = tampo(qq[None, :])[0]
        if np.isnan(tq): continue                                       # osso do quadril fora da projeção do assento
        s = float(np.nanmax(t - W[:, 1])) + 0.001
        if s > TETO or s < -0.04: continue
        PP = P + fw * f + np.array([0, s, 0]); den = g.dentro(PP[perto]); Rp = R[perto]
        n = int(den.sum()); gap = float(np.nanmin(W[:, 1] + s - t))
        regs = {str(r): int((den & (Rp == r)).sum()) for r in np.unique(Rp) if (den & (Rp == r)).sum()}
        if n == 0 and -0.002 <= gap <= 0.008:
            return f"SENTA: subida {s*100:.1f} cm, avanço {f*100:.0f} cm, 0 vértices dentro, pelve {gap*1000:+.1f} mm do tampo, quadril (osso) a {(q[1]+s - assento)*100:.1f} cm acima do tampo"
        if melhor is None or n < melhor[0]: melhor = (n, f, s, gap, regs)
    if melhor is None: return "RECUSADO: a pelve nunca fica sobre o tampo (avanço −5…+30 cm, subida ≤ 32 cm)"
    n, f, s, gap, regs = melhor
    return f"RECUSADO: melhor = subida {s*100:.1f} cm, avanço {f*100:.0f} cm, pelve {gap*1000:+.1f} mm -> {n} vértices dentro {regs}"
if __name__ == "__main__":
    out = []
    for tag, pad in [("Banco_027r", "sentado_antes_Banco_027r_q1_*.json"), ("Banco_027r", "sentado_antes_Banco_027r_q3_*.json"),
                     ("Banco_passeio", "sentado_antes_Banco_passeio_q1_*.json"), ("Banco_passeio", "sentado_antes_Banco_passeio_q3_*.json"),
                     ("Banco_alameda", "sentado_antes_Banco_alameda_q1_Morador_da_cidade_25_*.json"), ("Banco_alameda", "sentado_antes_Banco_alameda_q2_Morador_da_cidade_28_*.json")]:
        for arq in sorted(glob.glob(os.path.join(M, pad)))[:1]:
            out.append(f"{os.path.basename(arq)}: {caso(arq, tag)}"); print(out[-1])
    open(os.path.join(AQUI, "repro_regra2.txt"), "w", encoding="utf-8").write("\n".join(out) + "\n")
