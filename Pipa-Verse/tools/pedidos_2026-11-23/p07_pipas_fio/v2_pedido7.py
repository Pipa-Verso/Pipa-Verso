import sys, re, os
M = sys.argv[1]
for rot in ("PUX4_Vitor", "NAT5"):
    f = os.path.join(M, rot + "_resumo.txt")
    if not os.path.exists(f): print(f"{rot}: sem resumo"); continue
    t = open(f, encoding="utf-8").read()
    enr = re.findall(r"([0-9,]+)s ENROSCOU (\S+(?: \d)?) .*?pipa_id=(-?\d+)", t); volta = re.findall(r"([0-9,]+)s VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+)", t)
    for e in enr:
        v = [x for x in volta if x[2] == e[2]]
        dt = f"{float(v[0][0].replace(',', '.')) - float(e[0].replace(',', '.')):.0f} s" if v else "NÃO voltou no período"
        print(f"{rot}: {e[1]} enroscou aos {e[0]} s (pipa_id {e[2]}) → mesma pipa_id de volta ao ar: {dt}")
    for l in t.splitlines():
        if l.startswith(("enroscos no período", "fim:", "PipasEnroscadas", "quadro:")) or "foto " in l[:6]: print(f"  {rot} | {l.strip()[:200]}")
    c = os.path.join(M, rot + "_serie.csv")
    if os.path.exists(c):
        L = [x.split(";") for x in open(c, encoding="utf-8").read().splitlines()[1:] if x.strip()]
        print(f"  {rot} | série ({len(L)} amostras de 10 s): presas por amostra {[x[2] for x in L]}; maior maço por amostra {[x[4] for x in L]}")
f = os.path.join(M, "v2_regressao_fio.txt")
if os.path.exists(f): print("gancho × fio visível:", " | ".join(open(f, encoding="utf-8").read().strip().splitlines()[-3:]))
