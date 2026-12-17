# -*- coding: utf-8 -*-
"""P04 (25/11/2026): reprodução FORA do Unity da REGRA do banco (ordem do coordenador), com as malhas REAIS gravadas na V5c:
  - sentado = pés soltos: o ajuste dos pés NÃO puxa o quadril -> o corpo do despejo volta o ajuste medido no rastro (−ajuste);
  - a altura vem do tampo real sob o bumbum: a mesma busca do AssentoNpc (AssentoNpc.cs:165–198): pontos do joelho−9 cm até o quadril+60 cm,
    bumbum = até 5 cm à frente do quadril e até 5 cm acima dele; para cada avanço f (−5…+30 cm, 1 cm), subida s = maior (tampo − vértice do bumbum)
    + 1 mm (tampo procurado até 30 cm acima, ≥ 8 pontos do bumbum sobre o tampo), presa em [−4 cm, TETO];
  - vale só com 0 vértices do corpo dentro do banco E bumbum a −2…+8 mm do tampo; senão o lugar é RECUSADO (o NPC não senta ali).
Uso: python -I repro_regra.py <teto em m>     Saída: bancos/repro_regra_<teto>.txt"""
import sys, os, glob, csv, importlib.util
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__)); M = os.path.join(AQUI, "..", "medidas")
spec = importlib.util.spec_from_file_location("an", os.path.join(AQUI, "analisa_sentado.py")); an = importlib.util.module_from_spec(spec); spec.loader.exec_module(an)
TETO = float(sys.argv[1]) if len(sys.argv) > 1 else 0.20
def ajuste_do_rastro(tag):
    arq = os.path.join(M, f"rastro_antes_{tag}.csv")
    if not os.path.exists(arq): return None
    rs = list(csv.DictReader(open(arq, encoding="utf-8"), delimiter=";")); r = rs[-1]
    try: return float(r["congelado"] if r["suspenso"] == "True" else r["ajuste"]), float(r["ElevacaoAplicada"])
    except Exception: return None
ASSENTO = {"Banco_027r": 0.580, "Banco_passeio": 0.600, "Banco_alameda": 0.490}   # altura do assento do lugar (LugaresCidade.alturaAssento)
def caso(arq, tag):
    d, P, R, A, AT = an.ler(arq); g = an.Paridade(A, AT)
    aj = ajuste_do_rastro(tag); ajuste, elev = aj if aj else (0.0, 0.0)
    P = P + np.array([0.0, -ajuste - elev, 0.0])          # corpo SEM o ajuste dos pés e sem a elevação já aplicada (a busca refaz)
    q = np.array(d["quadril"], float) + np.array([0.0, -ajuste - elev, 0.0])
    fw = np.array(d["frente"], float); fw[1] = 0; fw /= np.linalg.norm(fw)
    loc_z = (P - q) @ fw; hipY = q[1]
    joelhoY = P[R == "coxa"][:, 1].min() if (R == "coxa").any() else hipY - 0.3
    pts_m = (P[:, 1] >= joelhoY - 0.09) & (P[:, 1] <= hipY + 0.6) & (R != "pe")
    lo, hi = A.min(0) - 0.4, A.max(0) + 0.4; pts_m &= np.all((P >= lo) & (P <= hi), axis=1)
    bum_m = pts_m & (loc_z < 0.05) & (P[:, 1] < hipY + 0.05)
    Q, QB = P[pts_m], P[bum_m]
    for k in range(0, 71):
        f = (1 if k % 2 == 1 else -1) * ((k + 1) // 2) * 0.01
        if f < -0.05 - 1e-6 or f > 0.30 + 1e-6: continue
        W = QB + fw * f; topo = g.topo_abaixo(W + np.array([0, 0.30, 0]))
        ok = np.isfinite(topo) & (topo > W[:, 1] - 0.5) & (np.abs(topo - ASSENTO[tag]) < 0.03)   # só o TAMPO do assento, nunca o encosto
        if ok.sum() < 8: continue
        s = min(max(float(np.max(topo[ok] - W[ok][:, 1])) + 0.001, -0.04), TETO)
        dentro = int(g.dentro(Q + fw * f + np.array([0, s, 0])).sum())
        WB = QB + fw * f + np.array([0, s, 0]); tb = g.topo_abaixo(WB + np.array([0, 0.05, 0])); okb = np.isfinite(tb) & (tb > WB[:, 1] - 0.5) & (np.abs(tb - ASSENTO[tag]) < 0.03)
        gap = float(np.min(WB[okb][:, 1] - tb[okb])) if okb.any() else float("nan")
        if dentro == 0 and -0.002 <= gap <= 0.008:
            return f"SENTA (bumbum mais baixo y {float(WB[okb][:,1].min()):.3f}, assento {ASSENTO[tag]:.3f}): subida {s*100:.1f} cm, avanço {f*100:.0f} cm, 0 vértices dentro, bumbum {gap*1000:+.1f} mm do tampo (ajuste dos pés tirado: {ajuste*100:+.1f} cm)"
    return f"RECUSADO: nenhuma subida ≤ {TETO*100:.0f} cm com 0 dentro e bumbum −2…+8 mm (ajuste dos pés tirado: {ajuste*100:+.1f} cm)"
if __name__ == "__main__":
    casos = [("Banco_027r", "sentado_antes_Banco_027r_q1_*.json"), ("Banco_027r", "sentado_antes_Banco_027r_q3_*.json"),
             ("Banco_passeio", "sentado_antes_Banco_passeio_q1_*.json"), ("Banco_passeio", "sentado_antes_Banco_passeio_q3_*.json"),
             ("Banco_alameda", "sentado_antes_Banco_alameda_q1_Morador_da_cidade_25_*.json"), ("Banco_alameda", "sentado_antes_Banco_alameda_q2_Morador_da_cidade_28_*.json")]
    out = []
    for tag, pad in casos:
        for arq in sorted(glob.glob(os.path.join(M, pad)))[:1]:
            out.append(f"{os.path.basename(arq)} [teto {TETO*100:.0f} cm]: {caso(arq, tag)}"); print(out[-1])
    open(os.path.join(AQUI, f"repro_regra_{int(TETO*100)}.txt"), "w", encoding="utf-8").write("\n".join(out) + "\n")
