# -*- coding: utf-8 -*-
# T26 b28 — diagnóstico da flutuação da fita com os números da rodada b25 (25/11 06:42). SÓ LEITURA do log; grava DIAGNOSTICO_numeros.txt aqui.
#   python diagnostico.py [caminho do b25_log.txt]
import re, sys, io, os
from collections import Counter
AQUI = os.path.dirname(os.path.abspath(__file__))
LOG = sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "..", "..", "rodada_b25_resultados", "b25_log.txt")
R = re.compile(r"^\s*(?P<caso>\S+) b25 osso c(?P<c>\d+) k(?P<k>\d+) \S+ p=\((?P<p>[^)]*)\): (?P<raio>\S+?)/orient\.(?P<ori>\S+) rUso (?P<ruso>\d+) \(largo (?P<largo>\d+) finoR (?P<finor>\d+) fino (?P<fino>\d+)\) "
               r"podeDeitar=(?P<pd>\w) levanta=(?P<lev>\w) bloq=(?P<bloq>[\d.,]+)s semApoio=(?P<sem>[\d.,]+)s nL=\((?P<nl>[^)]*)\) nAplic=\((?P<na>[^)]*)\) face=(?P<face>[-\d.,]+) cn=\((?P<cn>[^)]*)\) \| "
               r"varredura (?P<var>.*?) \| apoio (?P<apoio>.*?) cabe=(?P<cabe>\S+) parede (?P<parede>\S+)(?: mm)? borda (?P<borda>\S+)(?: mm)? \| em volta \((?P<ncol>\d+) colisores, (?P<nnor>\d+) normais\).*?"
               r"\| pele (?P<nv>\d+) vért\., pele-apoio mín (?P<pa>\S+) mm, dentro (?P<dentro>[-\d.,]+) mm => (?P<classe>.*)$")
SAI = []


def L(s=""):
    SAI.append(s); print(s)


def num(s):
    try: return float(s.replace(",", ".").lstrip(">"))
    except Exception: return None


def dist(v):
    v = sorted(x for x in v if x is not None)
    if not v: return "sem valor"
    q = lambda f: v[min(len(v) - 1, int(f * len(v)))]
    return "n=%d mín %.0f / p25 %.0f / mediana %.0f / p75 %.0f / máx %.0f" % (len(v), v[0], q(.25), q(.5), q(.75), v[-1])


ossos = []; nao = 0; folgas = {}
for ln in io.open(LOG, encoding="utf-8", errors="replace"):
    ln = ln.rstrip("\r\n")
    m2 = re.match(r"^\s*(\S+): folga no pouso por trecho \(mm\): (.*)$", ln)
    if m2: folgas[m2.group(1)] = [None if x == "-" else float(x) for x in m2.group(2).split()]
    if " b25 osso c" not in ln: continue
    m = R.match(ln)
    if not m: nao += 1; continue
    d = m.groupdict(); d["cls"] = re.split(r" \(", d["classe"])[0].strip()
    ma = re.match(r"(\d+) mm em (\S+) n=\(([^)]*)\)", d["apoio"]); d["apoio_mm"] = float(ma.group(1)) if ma else None
    d["apoio_n"] = ma.group(3) if ma else None; d["onde"] = ma.group(2) if ma else None
    for k in ("ruso", "largo", "finor", "fino"): d[k] = float(d[k])
    d["pa_mm"] = num(d["pa"]); d["k"] = int(d["k"]); d["cega"] = "CEGA" in d["var"].upper()
    f = folgas.get(d["caso"]); d["folga"] = f[d["k"]] if f and d["k"] < len(f) else None
    ossos.append(d)
L("T26 b28 — números da rodada b25 (%s)" % os.path.normpath(LOG))
L("linhas 'b25 osso' lidas: %d (não casaram com o formato: %d); casos: %d" % (len(ossos), nao, len({o["caso"] for o in ossos})))
tf = [x for f in folgas.values() for x in f if x is not None]
L("folga por trecho (todas as %d, inclui a raiz k0): %s; a <= 8 mm: %d" % (len(tf), dist(tf), sum(1 for x in tf if x <= 8)))
L("")
L("1. POR CLASSE — folga = menor distância pele->cenário (mm; 250 = nada a 25 cm); apoio = distância do OSSO ao apoio (raio contra a normal);")
L("   espessura real = apoio − (pele-apoio mín) = quanto a pele desce abaixo do osso, medida no pouso")
for cls, n in Counter(o["cls"] for o in ossos).most_common():
    g = [o for o in ossos if o["cls"] == cls]
    L("  %s: %d ossos" % (cls, n))
    L("     folga ............ %s; a <= 8 mm: %d" % (dist([o["folga"] for o in g]), sum(1 for o in g if o["folga"] is not None and o["folga"] <= 8)))
    L("     apoio (osso) ..... %s; sem apoio a 50 cm: %d" % (dist([o["apoio_mm"] for o in g]), sum(1 for o in g if o["apoio_mm"] is None)))
    L("     pele-apoio mín ... %s" % dist([o["pa_mm"] for o in g]))
    L("     espessura real ... %s" % dist([o["apoio_mm"] - o["pa_mm"] for o in g if o["apoio_mm"] is not None and o["pa_mm"] is not None]))
    L("     apoio − rUso ..... %s" % dist([o["apoio_mm"] - o["ruso"] for o in g if o["apoio_mm"] is not None]))
    L("     rUso %s | largo %s" % (dist([o["ruso"] for o in g]), dist([o["largo"] for o in g])))
    L("     finoR %s | fino %s" % (dist([o["finor"] for o in g]), dist([o["fino"] for o in g])))
    L("     raio/orientação: %s | podeDeitar %s | levanta %s | cabe %s | bloq>0: %d | CEGA: %d" % (dict(Counter(o["raio"] + "/" + o["ori"] for o in g)), dict(Counter(o["pd"] for o in g)),
      dict(Counter(o["lev"] for o in g)), dict(Counter(o["cabe"] for o in g)), sum(1 for o in g if num(o["bloq"])), sum(1 for o in g if o["cega"])))
L("")
L("2. RAIO USADO x ESTADO (todos os ossos)")
L("   estados: %s" % dict(Counter(o["raio"] + "/" + o["ori"] for o in ossos)))
L("   rUso == largo em %d de %d; rUso < largo (raio fino em uso) em %d" % (sum(1 for o in ossos if o["ruso"] >= o["largo"] - 1), len(ossos), sum(1 for o in ossos if o["ruso"] < o["largo"] - 1)))
L("   medidas do osso (todos): largo %s" % dist([o["largo"] for o in ossos]))
L("                            finoR %s" % dist([o["finor"] for o in ossos]))
L("                            fino  %s" % dist([o["fino"] for o in ossos]))
ap = [o for o in ossos if o["apoio_mm"] is not None and o["pa_mm"] is not None]
L("   ossos com apoio e pele medida: %d; espessura real (apoio − pele-apoio): %s" % (len(ap), dist([o["apoio_mm"] - o["pa_mm"] for o in ap])))
dt = [o for o in ap if o["ori"].startswith("deit")]
L("   só os de orientação deitada: %d; espessura real %s" % (len(dt), dist([o["apoio_mm"] - o["pa_mm"] for o in dt])))
L("       rUso %s" % dist([o["ruso"] for o in dt])); L("       fino %s" % dist([o["fino"] for o in dt]))
L("   deitados: (apoio − rUso) %s  => o osso para a ~rUso do apoio: a altura É o raio" % dist([o["apoio_mm"] - o["ruso"] for o in dt]))
L("   deitados com espessura real <= 8 mm: %d de %d; <= 20 mm: %d; <= 40 mm: %d" % (sum(1 for o in dt if o["apoio_mm"] - o["pa_mm"] <= 8), len(dt), sum(1 for o in dt if o["apoio_mm"] - o["pa_mm"] <= 20), sum(1 for o in dt if o["apoio_mm"] - o["pa_mm"] <= 40)))
L("")
L("3. VAO — o que há embaixo")
v = [o for o in ossos if o["cls"].startswith("VAO")]
L("   %d ossos; com apoio a <= 50 cm: %d (%s); sem nada a 50 cm: %d" % (len(v), sum(1 for o in v if o["apoio_mm"] is not None), dist([o["apoio_mm"] for o in v]), sum(1 for o in v if o["apoio_mm"] is None)))
L("   folga (pele->cenário em 6 eixos) %s; folga < 250: %d; folga <= 8: %d" % (dist([o["folga"] for o in v]), sum(1 for o in v if o["folga"] is not None and o["folga"] < 250), sum(1 for o in v if o["folga"] is not None and o["folga"] <= 8)))
L("   estados: %s | podeDeitar %s | nL zero: %d | cn zero: %d" % (dict(Counter(o["raio"] + "/" + o["ori"] for o in v)), dict(Counter(o["pd"] for o in v)), sum(1 for o in v if o["nl"] == "0.00,0.00,0.00"), sum(1 for o in v if o["cn"] == "0.00,0.00,0.00")))
L("   semApoio (s): %s" % dist([1000 * (num(o["sem"]) or 0) for o in v]).replace("mín", "mín(ms)"))
L("   colisores em volta: %s" % dict(Counter(o["ncol"] for o in v)))
L("   por caso: %s" % dict(Counter(o["caso"] for o in v)))
L("   altura y do osso por caso (mín..máx de todos os ossos / dos VAO):")
for caso in sorted({o["caso"] for o in ossos}):
    ys = [num(o["p"].split(",")[1]) for o in ossos if o["caso"] == caso]; yv = [num(o["p"].split(",")[1]) for o in v if o["caso"] == caso]
    ya = [num(o["p"].split(",")[1]) - o["apoio_mm"] / 1000 for o in ossos if o["caso"] == caso and o["apoio_mm"] is not None and o["apoio_n"] == "0.00,1.00,0.00"]
    L("     %-10s todos %.2f..%.2f | VAO %s | y do apoio horizontal %s" % (caso, min(ys), max(ys), ("%.2f..%.2f (n=%d)" % (min(yv), max(yv), len(yv))) if yv else "-", ("%.2f..%.2f" % (min(ya), max(ya))) if ya else "-"))
L("")
L("4. VARREDURA CEGA")
cg = [o for o in ossos if o["cega"]]
L("   %d ossos; classes: %s" % (len(cg), dict(Counter(o["cls"] for o in cg))))
for t, n in Counter(re.sub(r"\d+", "N", o["var"]) for o in ossos).most_common(8): L("   %4d x %s" % (n, t[:200]))
L("   dentro > 0 mm: cegos %d, não cegos %d" % (sum(1 for o in cg if num(o["dentro"])), sum(1 for o in ossos if not o["cega"] and num(o["dentro"]))))
L("   folga cegos %s" % dist([o["folga"] for o in cg])); L("   folga não cegos %s" % dist([o["folga"] for o in ossos if not o["cega"]]))
L("")
L("5. OS TRECHOS A <= 8 mm")
b = [o for o in ossos if o["folga"] is not None and o["folga"] <= 8]
L("   %d ossos (k>=1); classes %s; estados %s" % (len(b), dict(Counter(o["cls"] for o in b)), dict(Counter(o["raio"] + "/" + o["ori"] for o in b))))
L("   rUso %s | apoio %s | pele-apoio %s" % (dist([o["ruso"] for o in b]), dist([o["apoio_mm"] for o in b]), dist([o["pa_mm"] for o in b])))
L("   k: %s | casos: %s" % (sorted(Counter(o["k"] for o in b).items()), dict(Counter(o["caso"] for o in b))))
L("   parede <= 500: %d | borda <= 150: %d | colisores em volta %s" % (sum(1 for o in b if not o["parede"].startswith(">")), sum(1 for o in b if not o["borda"].startswith(">") and (num(o["borda"]) or 999) <= 150), dict(Counter(o["ncol"] for o in b))))
for o in b[:8]: L("     %s k%d %s/%s rUso %.0f apoio %s (n %s) pele-apoio %s folga %.0f parede %s borda %s cn=(%s) => %s" % (o["caso"], o["k"], o["raio"], o["ori"], o["ruso"], o["apoio_mm"], o["apoio_n"], o["pa"], o["folga"], o["parede"], o["borda"], o["cn"], o["cls"]))
L("")
L("6. NORMAL DO APOIO dos ossos com apoio: %s" % dict(Counter(o["apoio_n"] for o in ossos if o["apoio_n"]).most_common(8)))
lg = [o for o in dt if o["raio"] == "LARGO"]
L("   ossos de orientação deitada no raio LARGO: %d — podeDeitar=n %d | cabe!=sim %d | bloq>0 %d | levanta=s %d | nenhum desses (falta vizinho no mesmo plano/face) %d" % (len(lg),
  sum(1 for o in lg if o["pd"] != "s"), sum(1 for o in lg if o["cabe"] != "sim"), sum(1 for o in lg if num(o["bloq"])), sum(1 for o in lg if o["lev"] == "s"),
  sum(1 for o in lg if o["pd"] == "s" and o["cabe"] == "sim" and not num(o["bloq"]) and o["lev"] != "s")))
fn = [o for o in dt if o["raio"] != "LARGO"]
L("   ossos de orientação deitada no raio FINO: %d — rUso %s; folga %s" % (len(fn), dist([o["ruso"] for o in fn]), dist([o["folga"] for o in fn])))
io.open(os.path.join(AQUI, "DIAGNOSTICO_numeros.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
