# -*- coding: utf-8 -*-
# Pedido 06/12/2026 (postes) — do plano da rede (plano.py) para a lista do aplicador (plano_unity.json):
#  - postes de energia que saem (caminho na cena) + os objetos de vão que tocam neles (filhos de RE_Fiacao / Vila_Fiacao) + ramais
#    e descidas desses postes (ramal: saiu do jogo em 01/12, SemRamais; descida: eletroduto preso no poste, não pode ficar no ar);
#  - vãos novos: para cada cabo, a ponta no poste que FICA é a ponta de hoje (lida da malha no censo); os cabos de cada trecho são
#    emendados pela ponta no poste que sai (mesmo material, pontas a <= 0,6 m); cabo sem par (camada que não continua) não entra;
#  - postes de LUZ (sem fio): "um sim, um não" em cada fileira (ordem da árvore geradora mínima), e amontoados (< 6 m) saem;
#  - Fios_RE_ligacao_LajeNova: pedaço de 1,3 m solto no ar a 1,8–2,8 m do RE_0407 (sobra da ligação com a rede LN apagada no
#    item 02) — fio sem poste, sai (lei dos fios aéreos).
import os, sys, json, math, re, collections
os.environ.setdefault("LMAX", "75"); os.environ.setdefault("OFF", "2.5")
import plano as PL
from rede import LUZ, RA, FI, AQUI, cabos
NOS, AR, G, SAI, ESTICA = PL.NOS, PL.AR, PL.G, PL.SAI, PL.ESTICA
def xz(n): return PL.xz(n)
out = dict(postes_sai=[], vaos_sai=[], vaos_novos=[], ramais_sai=[], luz_sai=[], fios_soltos_sai=["ReeloCityBairros/RedeEletrica/RE_Fiacao/Fios_RE_ligacao_LajeNova"])
log = []
# ---------------- postes de energia que saem
for n in sorted(SAI):
    out["postes_sai"].append(dict(nome=n, caminho=NOS[n]["caminho"], motivo=SAI[n], x=NOS[n]["x"], z=NOS[n]["z"]))
# ---------------- vãos (objetos de topo) que saem: todo par original que toca poste que sai
pares_sai = [k for k in AR if k[0] in SAI or k[1] in SAI]
topos = set()
for k in pares_sai:
    for o in AR[k]:
        pai = o["caminho"].split("/" + o["topo"])[0]
        topos.add((pai, o["topo"]))
out["vaos_sai"] = [dict(pai=p, nome=t) for p, t in sorted(topos)]
# ---------------- vãos novos (emendas)
cabos_do_par = PL.cabos_do_par
semPar = 0
for v in json.load(open(os.path.join(AQUI, "plano_rede.json"), encoding="utf-8"))["novos"]:
    p = v["caminho"]
    corr, falta = PL.emenda(p); semPar += falta
    if not corr: log.append(f"SEM CABO no vão novo {p[0]}–{p[-1]}"); continue
    L = math.dist(xz(p[0]), xz(p[-1]))
    cab = []
    for c in corr:
        Lc = math.dist(c["a"], c["b"]); razao = sum(c["razoes"]) / len(c["razoes"])
        lados = 8 if "BT" in c["mat"] else 6
        cab.append(dict(mat=c["mat"], a=[round(x, 4) for x in c["a"]], b=[round(x, 4) for x in c["b"]], r=round(c["r"], 4), lados=lados,
                        flecha=round(ESTICA * razao * Lc, 3)))
    rede = corr[0]["rede"]
    out["vaos_novos"].append(dict(a=p[0], b=p[-1], caminho=p, rede=rede, L=round(L, 2), cabos=cab))
log.append(f"cabos sem par nas emendas (camada que não continua): {semPar}")
# ---------------- ramais / descidas dos postes que saem (pela caixa: o poste encosta num canto da caixa do ramal)
def dono(r):
    x0, x1, z0, z1 = float(r["bx0"]), float(r["bx1"]), float(r["bz0"]), float(r["bz1"])
    melhor = None
    for n, v in NOS.items():
        x, z = v["x"], v["z"]
        if x < x0 - 1.2 or x > x1 + 1.2 or z < z0 - 1.2 or z > z1 + 1.2: continue
        dc = min(math.hypot(x - cx, z - cz) for cx in (x0, x1) for cz in (z0, z1))
        if r["nome"].startswith("Descida_"): dc = math.hypot(x - (x0 + x1) / 2, z - (z0 + z1) / 2)
        if melhor is None or dc < melhor[0]: melhor = (dc, n)
    return melhor
nram = collections.Counter()
for r in RA:
    pai = "/".join(r["caminho"].split("/")[:-1])
    if not (pai.endswith("RedeEletrica/RE_Ramais") or pai.endswith("Bairro_Vila/Vila_Casas")): continue
    if not re.match(r"(Ramal_|Descida_)", r["nome"]): continue
    d = dono(r)
    if d is None or d[0] > 2.5: nram["sem dono"] += 1; continue
    if d[1] in SAI:
        out["ramais_sai"].append(dict(pai=pai, nome=r["nome"], poste=d[1], d=round(d[0], 2))); nram["sai " + r["nome"].split("_")[0]] += 1
    else: nram["fica"] += 1
log.append("ramais/descidas: " + str(dict(nram)))
# ---------------- enfeites pendurados (rabiola/tênis, desligados no jogo pela SemRamais) a <= 1 m de um vão que sai: saem com o vão
def _dseg(p, a, b):
    ax, az = a; bx, bz = b; px, pz = p; L2 = (bx - ax) ** 2 + (bz - az) ** 2 or 1e-9
    t = max(0, min(1, ((px - ax) * (bx - ax) + (pz - az) * (bz - az)) / L2)); return math.hypot(px - ax - t * (bx - ax), pz - az - t * (bz - az))
_sai = {(v["pai"], v["nome"]) for v in out["vaos_sai"]}; _cab = []
for k, objs in AR.items():
    for o in objs:
        pai = o["caminho"].split("/" + o["topo"])[0]
        for c in o["cab"]: _cab.append(((c["a"][0], c["a"][2]), (c["b"][0], c["b"][2]), (pai, o["topo"]) in _sai))
out["enfeites_sai"] = []
for r in RA:
    if not re.fullmatch(r"(Rabiola|Tenis)_(Vila|LN)_\d+", r["nome"]): continue
    p = ((float(r["bx0"]) + float(r["bx1"])) / 2, (float(r["bz0"]) + float(r["bz1"])) / 2)
    d, s = min((_dseg(p, a, b), s) for a, b, s in _cab)
    if s and d <= 1.0: out["enfeites_sai"].append(r["caminho"])
log.append(f"enfeites (rabiola/tênis) pendurados em vão que sai: {len(out['enfeites_sai'])}")
# ---------------- postes de LUZ (sem fio)
GRUPOS = [("ReeloCityBairros/Bairro_Praca", r"Poste_praca_"), ("ReeloCityBairros/Bairro_Praca/Praca_redonda", r"Praca_redonda_poste_"),
          ("ReeloCityBairros/Bairro_Parque", r"Poste_alameda_"), ("ReeloCityBairros/Bairro_Parque", r"Poste_bosque_"),
          ("ReeloCityBairros/Bairro_Parque", r"Poste_contorno_"), ("ReeloCityBairros/Bairro_Parque", r"Poste_palco_"),
          ("ReeloCityBairros/Bairro_Vila/Vila_Rua", r"Poste_\d+_Liso")]
luz_tot = 0; luz_sai = 0; porg = []
for pai, pre in GRUPOS:
    L = [r for r in LUZ if "/".join(r["caminho"].split("/")[:-1]) == pai and re.match(pre, r["nome"])]
    if not L: continue
    def P(r):
        if r["nome"].endswith("_Liso"): return ((float(r["bx0"]) + float(r["bx1"])) / 2, (float(r["bz0"]) + float(r["bz1"])) / 2)
        return (float(r["x"]), float(r["z"]))
    pts = [P(r) for r in L]; n = len(L)
    # árvore geradora mínima (Prim) + ordem em profundidade = a ordem da fileira
    dentro = {0}; filhos = collections.defaultdict(list)
    while len(dentro) < n:
        d, i, j = min((math.dist(pts[i], pts[j]), i, j) for i in dentro for j in range(n) if j not in dentro)
        filhos[i].append(j); dentro.add(j)
    ordem = []; pilha = [0]
    while pilha:
        i = pilha.pop(); ordem.append(i)
        pilha += sorted(filhos[i], key=lambda j: -math.dist(pts[i], pts[j]))
    sai = set(ordem[0::2])               # um sim, um não (começa tirando: mais da metade)
    fica = [i for i in range(n) if i not in sai]
    for i in list(fica):                 # amontoados: dois que ficam a < 6 m -> sai um
        if i in sai: continue
        for j in fica:
            if j != i and j not in sai and math.dist(pts[i], pts[j]) < 6.0: sai.add(j)
    if len(sai) == n: sai.discard(ordem[1] if n > 1 else ordem[0])   # nunca a fileira inteira
    for i in sorted(sai): out["luz_sai"].append(dict(pai=pai, nome=L[i]["nome"], x=pts[i][0], z=pts[i][1]))
    luz_tot += n; luz_sai += len(sai); porg.append(f"{pre.rstrip('_')}: {n} -> ficam {n - len(sai)}")
log.append(f"postes de luz (objetos): {luz_tot}, saem {luz_sai}; " + "; ".join(porg))
log.append("ornamentais da Laje Nova (malha fundida Postes_ornamentais): recortados no aplicador, um sim, um não")
json.dump(out, open(os.path.join(AQUI, "plano_unity.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
txt = [f"postes de energia que saem: {len(out['postes_sai'])}", f"objetos de vão que saem: {len(out['vaos_sai'])}",
       f"vãos novos: {len(out['vaos_novos'])} (cabos {sum(len(v['cabos']) for v in out['vaos_novos'])})",
       f"ramais/descidas que saem: {len(out['ramais_sai'])}", f"postes de luz que saem: {len(out['luz_sai'])}"] + log
open(os.path.join(AQUI, "plano_final.txt"), "w", encoding="utf-8").write("\n".join(txt) + "\n")
print("\n".join(txt))
