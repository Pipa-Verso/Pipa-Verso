# -*- coding: utf-8 -*-
# T26 b27: comparação da subida "antes" x "depois" para a VARIANTE TOPO INTEIRO = o comparar.py do b26 (alturas ± 2 cm, tempos ± 10 %,
# depois PASSOU) MAIS a posição em que o jogador fica na laje com o controlador já LIGADO ("a X m do vão", da linha "escada <id>"):
# ± 5 cm entre antes e depois — se a caixa bloqueasse ou empurrasse o jogador ao ligar o controlador, ele pararia em outro lugar.
#   python comparar_topo.py ANTES.txt DEPOIS.txt      saída 0 = igual e passou; 1 = diferente / não passou / não mediu
import sys, io, os, re, subprocess
TOL_VAO = 0.05
if len(sys.argv) != 3: print("uso: comparar_topo.py ANTES.txt DEPOIS.txt"); sys.exit(2)
r = subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "comparar.py"), sys.argv[1], sys.argv[2]],
                   capture_output=True, text=True, encoding="utf-8", errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
print((r.stdout + r.stderr).strip()); ruim = [] if r.returncode == 0 else ["comparar.py: diferente / não passou"]


def vaos(arq):
    d = {}
    try:
        for l in io.open(arq, encoding="utf-8").read().splitlines():
            m = re.match(r"escada (\d+) .*?saiu no topo \w+ \(y [^,]*, a ([0-9.,-]+) m do v", l)
            if m:
                try: d[m.group(1)] = float(m.group(2).replace(",", "."))
                except ValueError: pass
    except IOError:
        pass
    return d


a, b = vaos(sys.argv[1]), vaos(sys.argv[2])
for k in sorted(set(a) | set(b)):
    if k not in a or k not in b: ruim.append("escada %s: sem a posição na laje no %s" % (k, "antes" if k not in a else "depois")); continue
    print("escada %s: na laje, com o controlador ligado, a %.3f m do vão antes e a %.3f m depois" % (k, a[k], b[k]))
    if abs(a[k] - b[k]) > TOL_VAO: ruim.append("escada %s: posição na laje mudou %.3f -> %.3f m do vão (> 5 cm: bloqueado/empurrado?)" % (k, a[k], b[k]))
if not b: ruim.append("DEPOIS sem a linha 'escada <id>' com a posição na laje")
if ruim: print("DIFERENTE (topo inteiro): " + " | ".join(ruim)); sys.exit(1)
print("IGUAL (topo inteiro): posição na laje ± 5 cm em %d escada(s)" % len(b)); sys.exit(0)
