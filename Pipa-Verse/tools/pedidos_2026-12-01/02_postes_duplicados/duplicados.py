# L02: duplicados. (1) pares de postes a < 5 m com nomes; (2) cada poste da rede ANTIGA LN: distância até o fio/poste da rede RE
# (linha paralela na mesma calçada = duplicado); (3) postes de luz colados (< 5 m) em poste RE (que já tem luminária LED);
# (4) trechos de fio LN que correm a < 4 m de um fio RE (paralelos).
import json, re, collections, numpy as np
from scipy.spatial import cKDTree
from shapely.geometry import LineString, Point
from shapely.strtree import STRtree
P = json.load(open("postes.json", encoding="utf-8")); PN = {p["nome"]: p for p in P}
V = json.load(open("vaos_hoje.json"))
out = open("duplicados.txt", "w", encoding="utf-8")
def w(*a): print(*a, file=out)
XY = np.array([[p["x"], p["z"]] for p in P]); kd = cKDTree(XY)
w("== (1) PARES a < 5 m (centro a centro) ==")
for a, b in sorted(kd.query_pairs(5.0), key=lambda ab: np.linalg.norm(XY[ab[0]] - XY[ab[1]])):
    A, B = P[a], P[b]; d = np.linalg.norm(XY[a] - XY[b])
    w(f"  {d:4.1f} m  {A['nome']:24s}[{A['classe']}]  x  {B['nome']:24s}[{B['classe']}]   em ({A['x']:.1f}; {A['z']:.1f})  {A['caminho'].split('/')[1] if '/' in A['caminho'] else ''}")
def seg(a, b): return LineString([(PN[a]["x"], PN[a]["z"]), (PN[b]["x"], PN[b]["z"])])
RE_L = [seg(a, b) for a, b, r in V if r in ("RE", "RE_I08b") or (r == "I08c" and a.startswith("Poste_RE") and b.startswith("Poste_RE"))]
TR = STRtree(RE_L)
def d_re(x, z):
    q = Point(x, z); idx = TR.query(q.buffer(30)); return min((RE_L[i].distance(q) for i in idx), default=99)
REP = np.array([[p["x"], p["z"]] for p in P if p["classe"] in ("RE", "RE_I08c")]); kre = cKDTree(REP)
w("\n== (2) postes da rede ANTIGA da Laje Nova: distância ao fio RE mais perto / ao poste RE mais perto ==")
dup, excl = [], []
for p in sorted((p for p in P if p["classe"] in ("LN_antiga", "LN_I08c")), key=lambda p: p["nome"]):
    df = d_re(p["x"], p["z"]); dp = kre.query([p["x"], p["z"]])[0]
    tag = "DUPLICADO (rede RE na mesma calçada)" if df < 4.0 else "só a antiga cobre este ponto"
    (dup if df < 4.0 else excl).append(p["nome"])
    w(f"  {p['nome']:22s} ({p['x']:7.1f}; {p['z']:6.1f}) fio RE a {df:5.1f} m, poste RE a {dp:5.1f} m -> {tag}")
w(f"  => duplicados: {len(dup)}  {dup}\n  => só a antiga: {len(excl)}  {excl}")
w("\n== (3) postes de LUZ a < 5 m de um poste RE (o RE já tem braço + luminária LED) ==")
nl = 0
for p in P:
    if p["classe"] != "luz": continue
    d, j = kre.query([p["x"], p["z"]])
    if d < 5.0:
        nl += 1; w(f"  {p['nome']:26s} ({p['x']:7.1f}; {p['z']:7.1f}) a {d:3.1f} m de poste RE   {p['caminho']}")
w(f"  => {nl} postes de luz colados em poste RE")
w("\n== (4) fios LN paralelos a fio RE (>= 50 % do vão a < 4 m de um fio RE) ==")
for a, b, r in V:
    if not r.startswith("LN"): continue
    s = seg(a, b); n = max(2, int(s.length / 1.0)); pts = [s.interpolate(i / n, normalized=True) for i in range(n + 1)]
    f = sum(d_re(q.x, q.y) < 4.0 for q in pts) / len(pts)
    if f >= 0.5: w(f"  Fios_LN {a[-3:]}_{b[-3:]}  L {s.length:5.1f} m  {f*100:3.0f} % colado num fio RE")
# densidade: postes de energia a < 12 m de outro poste de energia de OUTRA rede
w("\n== (5) postes de energia com outro poste de energia de OUTRA rede a < 12 m ==")
E = [p for p in P if p["classe"] != "luz"]; EXY = np.array([[p["x"], p["z"]] for p in E]); ke = cKDTree(EXY)
fam = lambda c: "RE" if c.startswith("RE") else ("LN" if c.startswith("LN") else "Vila")
c = collections.Counter()
for i, j in ke.query_pairs(12.0):
    if fam(E[i]["classe"]) != fam(E[j]["classe"]) and not (E[i]["classe"].endswith("I08c") or E[j]["classe"].endswith("I08c")): c[(fam(E[i]["classe"]), fam(E[j]["classe"]))] += 1
w("  pares (sem contar os ligamentos I08c):", dict(c))
out.close(); print(open("duplicados.txt", encoding="utf-8").read())
