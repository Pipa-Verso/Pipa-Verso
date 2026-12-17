# -*- coding: utf-8 -*-
"""P04_V5c (25/11/2026): decide FORA do Play se o patch 8 entra. Lê medidas/rastro_<fase>_<assento>.csv (p04_rastro_sentar.cs) e mostra, por assento:
o ajuste dos pés NO QUADRO em que o AssentoNpc terminou a medida (Medido passa a True), o ajuste congelado depois que a solução vale (suspenso True),
a diferença (= quanto o corpo fica fora da subida calculada) e a queda do osso do quadril entre os dois momentos. Regra: |diferença| ≥ 1 cm em
assentos aceitos pelo jogo = causa confirmada → aplicar o patch 8 (congelar os pés antes de medir) e medir a fase "depois".
Uso: python -I analisa_rastro.py [fase]"""
import sys, glob, os, csv
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__)); fase = sys.argv[1] if len(sys.argv) > 1 else "antes"
def f(x):
    try: return float(x)
    except Exception: return float("nan")
for arq in sorted(glob.glob(os.path.join(AQUI, "..", "medidas", f"rastro_{fase}_*.csv"))):
    rs = list(csv.DictReader(open(arq, encoding="utf-8"), delimiter=";")); nome = os.path.basename(arq)[7:-4]
    im = next((i for i, r in enumerate(rs) if r["medido"] == "True"), None); iv = next((i for i, r in enumerate(rs) if r["suspenso"] == "True"), None)
    if im is None: print(f"{nome}: o AssentoNpc não terminou a medida em {rs[-1]['t'] if rs else 0} s"); continue
    a_med = f(rs[im - 1]["ajuste"]) if im > 0 else f(rs[im]["ajuste"]); fim = rs[-1]
    a_fim = f(fim["congelado"]) if fim["suspenso"] == "True" else f(fim["ajuste"])
    print(f"{nome}: medida em t={rs[im]['t']} s (ajuste {a_med*100:+.1f} cm) | suspenso desde t={rs[iv]['t'] if iv is not None else '—'} | fim t={fim['t']}: "
          f"ajuste congelado {a_fim*100:+.1f} cm, elevação {f(fim['ElevacaoAplicada'])*100:.1f} cm (subida medida {f(fim['subidaMed'])*100:.1f}), "
          f"valendo={fim['valendo']}, CorrecaoSentado {f(fim['CorrecaoSentado'])*100:.1f} cm | DIFERENÇA do ajuste {(a_fim - a_med)*100:+.1f} cm "
          f"| quadril y {f(rs[im]['quadril_y']):.3f} → {f(fim['quadril_y']):.3f}")
