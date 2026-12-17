# -*- coding: utf-8 -*-
# T26 b18 rev6: grava no TOPO do PROVA.txt um bloco com os resultados de simulações (lidos direto das saídas, sem copiar à mão).
#   python gravar_prova.py "TÍTULO" texto.txt saida1.txt [saida2.txt ...]
# Para cada caso de queda/fresta: mm (todos os quadros, 0 incluído), consultas média/p95/pior e ms a 1,9 µs, parados, ocultos.
import io, os, re, sys, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); US = 1.9e-3   # ms por consulta (medida do projeto: 133 ms / 70 812 raios)


def ler(p):
    b = open(p, "rb").read()
    try: return b.decode("utf-8")
    except UnicodeDecodeError: return b.decode("cp1252", "replace")


titulo = sys.argv[1]; texto = ler(sys.argv[2]).rstrip() if sys.argv[2] != "-" else ""
out = [titulo + "  (gravado %s)" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M"), ""]
if texto: out += [texto, ""]
for p in sys.argv[3:]:
    L = ler(p).splitlines(); out.append("  [%s]  %s" % (os.path.basename(p), L[0].strip() if L else "VAZIO"))
    nome = None
    for l in L:
        m = re.match(r"\s{2}(\S.*?)\s+fim\s+([\d.]+) mm", l)
        if m: nome = m.group(1); q0 = re.search(r"\(quadro 0:\s*(\d+)\)", l); q0 = int(q0.group(1)) if q0 else -1; continue
        m = re.search(r"TODOS os quadros \(0 inclu.do\): pior ([\d.]+) mm \| parados .*? (\d+) de (\d+) = ([\d.]+)%, maior sequ.ncia (\d+) \| ocultos .*? (\d+), partida sem dire..o livre (\d+) \| consultas m.dia (\d+), p50 (\d+), p95 (\d+), pior (\d+)", l)
        if m and nome:
            mm, par, tot, pc, seq, oc, sem, med, p50, p95, pior = m.groups()
            out.append("    %-44s pior %6s mm (quadro 0 incluído) | consultas média %4s p95 %4s pior %4s (quadro 0: %4d) = %.2f / %.2f / %.2f ms (quadro 0: %.2f) | parados %3s de %s = %5s%%, maior sequência %s | ocultos %s, partida sem direção livre %s"
                       % (nome, mm, med, p95, pior, q0, int(med) * US, int(p95) * US, int(pior) * US, q0 * US, par, tot, pc, seq, oc, sem))
            fg = re.search(r"folga no pouso ([\d.]+) mm", l)
            if fg: out[-1] += " | folga no pouso %s mm" % fg.group(1)
            nome = None; continue
        if re.search(r"casos |PARADOS|CUSTO|TOTAL|Traceback|Error", l): out.append("    " + l.strip())
    out.append("")
out.append("=" * 134)
pv = os.path.join(AQUI, "PROVA.txt"); velho = io.open(pv, encoding="utf-8").read()
io.open(pv, "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n" + velho)
print("\n".join(out))
