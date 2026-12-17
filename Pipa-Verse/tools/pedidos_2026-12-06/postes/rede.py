# -*- coding: utf-8 -*-
# Pedido 06/12/2026 (postes): lê o censo do editor (p06_censo.cs -> censo_*.tsv) e monta a rede de ENERGIA com fio:
#   nós  = Poste_RE_####, PosteEnergia_LN_###, e os postes do modelo PosteGLB/LIB_Poste_rua/Postes fora da Vila que o item 11
#          (02/12) ligou com fio (Fios_RE_I11_*) — esses NÃO são poste de luz: têm cruzeta e fio;
#   arestas = objetos filhos diretos de RedeEletrica/RE_Fiacao (Fios_RE_<A>_<B>, Fios_RE_I02_<A>_<B>, Fios_RE_I11_<A>_<B>...),
#          agrupados por par de postes (MT, BT e telecom do mesmo par = uma aresta com vários objetos).
import csv, re, os, math, collections
AQUI = os.path.dirname(os.path.abspath(__file__))
def tsv(n): return list(csv.DictReader(open(os.path.join(AQUI, n), encoding="utf-8"), delimiter="\t"))
EN, LUZ, FI, RA = tsv("censo_energia.tsv"), tsv("censo_luz.tsv"), tsv("censo_fios.tsv"), tsv("censo_ramais.tsv")
TOK = re.compile(r"(Poste_RE_\d{4}|PosteEnergia_LN_\d{3}|Poste_rua_\d{3}(?:\.\d{3})?|Poste_\d{2,3}(?:\.\d{3})?|\d{4})")
def nome_no(t): return "Poste_RE_" + t if re.fullmatch(r"\d{4}", t) else t
FIACAO = "ReeloCityBairros/RedeEletrica/RE_Fiacao/"
def pontas(nome):
    for s in (nome, re.sub(r"\.\d+$", "", nome)):
        s = re.sub(r"^Fios_RE_", "", s); s = re.sub(r"^I\d+[a-z]?_", "", s)
        m = re.fullmatch(TOK.pattern + "_" + TOK.pattern, s)
        if m: return (nome_no(m.group(1)), nome_no(m.group(2)))
    return None
def cabos(txt):
    out = []
    for c in txt.split():
        n, a, b, r, f = c.split("|")
        out.append(dict(nv=int(n), a=tuple(map(float, a.split(";"))), b=tuple(map(float, b.split(";"))), r=float(r), f=float(f)))
    return out
# ---- postes (nós). Posição = Transform do poste (base). Para os RE é a base no chão.
POS = {}
for r in EN:
    if r["ativo"] == "True": POS[r["nome"]] = dict(x=float(r["x"]), y=float(r["y"]), z=float(r["z"]), caminho=r["caminho"], tipo="RE" if r["nome"].startswith("Poste_RE_") else "LN", prefab=r["prefab"] == "True")
LUZPOS = {}
for r in LUZ:
    LUZPOS.setdefault(r["nome"], []).append(r)
# ---- arestas
ARESTA = collections.defaultdict(list)    # (a, b) ordenado -> [linhas do censo de fios (objeto de topo + filhos)]
SEMPAR = []
for r in FI:
    if not r["caminho"].startswith(FIACAO): continue
    resto = r["caminho"][len(FIACAO):]; topo = resto.split("/")[0]
    p = pontas(topo)
    if p is None: SEMPAR.append(topo); continue
    ARESTA[tuple(sorted(p))].append(dict(r, topo=topo, filho="/" in resto, cab=cabos(r["cabos"]) if r["cabos"] else []))
# postes I11 (modelo da Vila fora da Vila) que aparecem em vãos
for (a, b) in list(ARESTA):
    for n in (a, b):
        if n in POS: continue
        cand = [c for c in LUZPOS.get(n, []) if "/Bairro_Vila/" not in c["caminho"]]
        if len(cand) == 1: c = cand[0]; POS[n] = dict(x=float(c["x"]), y=float(c["y"]), z=float(c["z"]), caminho=c["caminho"], tipo="I11", prefab=c["prefab"] == "True")
        else: POS[n] = None
VIZ = collections.defaultdict(set)
for a, b in ARESTA: VIZ[a].add(b); VIZ[b].add(a)
def dist2(a, b): A, B = POS[a], POS[b]; return math.hypot(A["x"] - B["x"], A["z"] - B["z"])

if __name__ == "__main__":
    print("postes de energia (nós):", collections.Counter(v["tipo"] for v in POS.values() if v))
    print("nós sem posição/ambíguos:", [n for n, v in POS.items() if v is None])
    print("objetos sem par:", len(SEMPAR), SEMPAR[:10])
    print("arestas:", len(ARESTA))
    sem = [n for n in POS if POS[n] and n not in VIZ]
    print("postes de energia sem nenhuma aresta:", len(sem), sem[:20])
    g = collections.Counter(len(VIZ[n]) for n in POS if POS[n])
    print("grau:", sorted(g.items()))
    L = sorted(dist2(a, b) for a, b in ARESTA if POS.get(a) and POS.get(b))
    print("vãos (m): min %.1f mediana %.1f p90 %.1f max %.1f" % (L[0], L[len(L) // 2], L[int(.9 * len(L))], L[-1]))
    k = collections.Counter(tuple(sorted(set(o["material"][:8] for o in v if o["material"]))) for v in ARESTA.values())
    print("camadas por aresta:", k.most_common(8))
