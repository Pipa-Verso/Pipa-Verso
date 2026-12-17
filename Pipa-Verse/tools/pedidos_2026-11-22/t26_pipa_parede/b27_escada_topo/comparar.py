# -*- coding: utf-8 -*-
# T26 b21: compara a subida "antes" com a "depois" (linhas DADO; dos arquivos escada_subida_<modo>.txt do t26_escada_subida.cs).
#   python comparar.py ANTES.txt DEPOIS.txt     saída 0 = IGUAL e PASSOU em todas; 1 = diferente / não passou / não mediu
# Regra (pedido): depois PASSOU; alturas (inicial, máxima) ± 2 cm; tempos (subida, descida) ± 10 %; mesmas escadas nos dois.
import sys, io
TOL_ALT = 0.02; TOL_TEMPO = 0.10


def ler(arq):
    d = {}
    try:
        for l in io.open(arq, encoding="utf-8").read().splitlines():
            c = l.split(";")
            if len(c) >= 14 and c[0] == "DADO" and c[2].isdigit(): d[c[2]] = c
    except IOError:
        pass
    return d


def num(s):
    try:
        v = float(s); return v if v == v else None
    except ValueError:
        return None


if len(sys.argv) != 3: print("uso: comparar.py ANTES.txt DEPOIS.txt"); sys.exit(2)
a, b = ler(sys.argv[1]), ler(sys.argv[2]); ruim = []
if not a: ruim.append("ANTES não mediu nenhuma escada")
if not b: ruim.append("DEPOIS não mediu nenhuma escada")
for k in sorted(set(a) | set(b)):
    if k not in a or k not in b: ruim.append("escada %s: falta no %s" % (k, "antes" if k not in a else "depois")); continue
    x, y = a[k], b[k]
    if y[13] != "SIM": ruim.append("escada %s: depois NÃO PASSOU" % k)
    if x[13] != "SIM": ruim.append("escada %s: antes NÃO PASSOU (a referência já não sobe: defeito anterior aos colisores)" % k)
    for i, nome in ((4, "altura inicial"), (5, "altura máxima")):
        p, q = num(x[i]), num(y[i])
        if p is None or q is None: ruim.append("escada %s: %s sem número" % (k, nome))
        elif abs(p - q) > TOL_ALT: ruim.append("escada %s: %s %.3f -> %.3f (> 2 cm)" % (k, nome, p, q))
    for i, nome in ((7, "tempo de subida"), (10, "tempo de descida")):
        p, q = num(x[i]), num(y[i])
        if p is None or q is None: ruim.append("escada %s: %s sem número" % (k, nome))
        elif abs(p - q) > TOL_TEMPO * max(p, 1e-6): ruim.append("escada %s: %s %.3f -> %.3f s (> 10 %%)" % (k, nome, p, q))
    print("escada %s: antes %s | depois %s" % (k, ";".join(x[3:]), ";".join(y[3:])))
if ruim:
    print("DIFERENTE: " + " | ".join(ruim)); sys.exit(1)
print("IGUAL: %d escadas, depois PASSOU em todas, alturas ± 2 cm, tempos ± 10 %%" % len(b)); sys.exit(0)
