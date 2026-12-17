# -*- coding: utf-8 -*-
# Pedido 06/12/2026 — Eduardo: "tirar mais da metade dos postes" (os dois tipos). PLANO DOS POSTES DE ENERGIA (com fio).
# Entrada: censo do editor (rede.py). Redes: RE (RedeEletrica/RE_Fiacao: RE + LN dos becos + postes I11) e Vila (Vila_Fiacao).
# Regra (pedido): "um sim, um não" ao longo de cada linha; o fio dos dois vãos vizinhos vira UM vão aéreo esticado entre os postes
# que ficam, preso nos mesmos pontos de hoje (a ponta de cada cabo no poste que fica é a ponta de hoje, lida da malha).
# Um poste só sai se:
#   - cada par de vizinhos que passa por ele em linha reta vira um vão novo válido:
#       L <= LMAX; todo poste do caminho a <= OFF da reta (não corta esquina); regra T12 'linha' (nunca por dentro da rua, nunca em
#       diagonal, atravessa só em ângulo reto, mesmo nível/rampa <= 12 %, telecom >= 4,5 m do chão) e não passa por prédio (predios.py);
#   - todo vizinho que não ganha vão novo continua com pelo menos 1 vão (lei: poste de energia sem fio não pode existir);
#   - não é fixo (5 LN dos becos e as 2 pontes 0914/0915 do item 02 — decisão dele; postes da ligação RE x Vila).
# Poste de energia SEM NENHUM vão hoje (só tinha ramal, e os ramais saíram do jogo em 01/12) sai (lei: sem fio não existe).
# Saída: plano.json (para o aplicador), plano.txt (legível), plano_vaos.txt.
import os, sys, json, math, re, collections, itertools
from rede import *
RAIZ = "D:/Pipa Verse/Pipa-Verse"
if os.path.exists(RAIZ + "/tools/.PARAR_MEMORIA"): print("RECUSADO: .PARAR_MEMORIA"); sys.exit(4)
sys.path.insert(0, RAIZ + "/tools/pedidos_2026-11-26/t02_t12_fios"); sys.path.insert(0, RAIZ + "/tools/pedidos_2026-11-29/i08_postes_fio")
import t12_regra as RG
from predios import predio_no_vao
LMAX = float(os.environ.get("LMAX", "75")); OFF = float(os.environ.get("OFF", "2.5")); ESTICA = 0.75; PARCIAL = os.environ.get("PARCIAL", "1") == "1"
RECUSA = set()     # pares recusados pelo medir do Unity (colisor real / chão real): recusa_unity.txt "A|B"
if os.path.exists(os.path.join(AQUI, "recusa_unity.txt")):
    for l in open(os.path.join(AQUI, "recusa_unity.txt"), encoding="utf-8"):
        if "|" in l: a, b = l.strip().split("|")[:2]; RECUSA.add(frozenset((a, b)))

# ---------------- rede da Vila (Vila_Fiacao/Fios_*): os nomes da Vila não dizem as pontas (Fios_01_01, Fios_06_01...), então cada
# vão é ligado aos 2 postes de Vila_Rua mais perto das pontas dos cabos (todas as pontas a <= 1,5 m do pivô do poste: cruzeta).
# Os 8 Poste_##_Liso não têm nenhum cabo: são postes lisos SEM fio (luz) e vão para o plano de luz.
VILA_POS = {}
for r in LUZ:
    if "/Bairro_Vila/Vila_Rua/" not in r["caminho"] or r["nome"].endswith("_Liso"): continue
    if not re.fullmatch(r"Poste_\d+(\.\d+)?", r["nome"]): continue
    VILA_POS["Vila:" + r["nome"]] = dict(x=float(r["x"]), y=float(r["y"]), z=float(r["z"]), caminho=r["caminho"], tipo="Vila")
VILA_AR = collections.defaultdict(list)
for r in FI:
    if "/Bairro_Vila/Vila_Fiacao/" not in r["caminho"]: continue
    resto = r["caminho"].split("/Vila_Fiacao/")[1]; topo = resto.split("/")[0]
    cb = cabos(r["cabos"]) if r["cabos"] else []
    if not cb: continue
    vot = collections.Counter()
    for c in cb:
        for e in (c["a"], c["b"]):
            d, n = min((math.hypot(v["x"] - e[0], v["z"] - e[2]), n) for n, v in VILA_POS.items())
            if d > 1.5: raise SystemExit(f"ponta de cabo da Vila longe de poste: {topo} {e} {n} {d:.2f}")
            vot[n] += 1
    a, b = [n for n, _ in vot.most_common(2)]
    VILA_AR[tuple(sorted((a, b)))].append(dict(r, topo=topo, filho="/" in resto, cab=cb, rede="Vila"))
for k in ARESTA:
    for o in ARESTA[k]: o["rede"] = "RE"
NOS = {n: v for n, v in POS.items() if v}; NOS.update(VILA_POS)
AR = dict(ARESTA); AR.update(VILA_AR)
def xz(n): return (NOS[n]["x"], NOS[n]["z"])
def b3(n): return (NOS[n]["x"], NOS[n]["z"], NOS[n]["y"])

# ---------------- fixos
FIXO = {n for n in NOS if n.startswith("PosteEnergia_LN_")} | {"Poste_RE_0914", "Poste_RE_0915", "Poste_RE_0391", "Vila:Poste_26"}
# ---------------- grafo dinâmico: aresta (frozenset) -> caminho [a, ..., b] de postes ORIGINAIS
G = collections.defaultdict(dict)
for (a, b) in AR:
    if a in NOS and b in NOS: G[a][b] = [a, b]; G[b][a] = [b, a]
SAI = {}            # poste -> motivo
for n in NOS:
    if not G[n]: SAI[n] = "sem nenhum vão hoje (só ramal; ramais saíram do jogo em 01/12)"

def off(path):
    (ax, az), (cx, cz) = xz(path[0]), xz(path[-1]); L = math.hypot(cx - ax, cz - az) or 1e-6
    return max((abs((cx - ax) * (az - xz(p)[1]) - (ax - xz(p)[0]) * (cz - az)) / L for p in path[1:-1]), default=0.0)

TOL_EMENDA = 0.8
def cabos_do_par(a, b):
    k = tuple(sorted((a, b))); res = []
    for o in AR[k]:
        for c in o["cab"]:
            ea, eb = (c["a"], c["b"]) if math.dist((c["a"][0], c["a"][2]), xz(a)) <= math.dist((c["b"][0], c["b"][2]), xz(a)) else (c["b"], c["a"])
            L = math.dist(ea, eb)
            res.append(dict(mat=o["material"], a=ea, b=eb, r=c["r"], razao=c["f"] / max(L, 1e-3), nv=c["nv"], rede=o["rede"], obj=o["caminho"]))
    return res
def emenda(p):
    """Cabos do vão novo pelo caminho p: (lista, faltas). Cada cabo do 1º trecho segue pelo poste que sai até o cabo do trecho
    seguinte do mesmo material com a ponta a <= TOL_EMENDA; faltas = cabos que não continuam (camada que muda naquele poste)."""
    corr = [dict(c, razoes=[c["razao"]]) for c in cabos_do_par(p[0], p[1])]; faltas = 0
    for k in range(1, len(p) - 1):
        prox = cabos_do_par(p[k], p[k + 1]); usado = set(); novo = []
        for c in corr:
            cand = [(math.dist(c["b"], q["a"]), j) for j, q in enumerate(prox) if q["mat"] == c["mat"] and j not in usado]
            cand = [cj for cj in cand if cj[0] <= TOL_EMENDA]
            if not cand: faltas += 1; continue
            d, j = min(cand); usado.add(j); q = prox[j]
            novo.append(dict(c, b=q["b"], razoes=c["razoes"] + [q["razao"]]))
        faltas += len(prox) - len(usado); corr = novo
    return corr, faltas
CACHE = {}
def valido(path):
    a, c = path[0], path[-1]; k = (a, c, tuple(path))
    if k in CACHE: return CACHE[k]
    L = math.dist(xz(a), xz(c)); m = None
    if frozenset((a, c)) in RECUSA: m = "recusado no Unity (colisor/chão real)"
    elif L > LMAX: m = f"vão de {L:.1f} m > {LMAX:.0f} m"
    elif off(path) > OFF: m = f"corta a esquina ({off(path):.1f} m fora da reta)"
    elif not emenda(path)[0] or (not PARCIAL and emenda(path)[1] > 0): m = "cabos não continuam (troca de camada MT/BT no poste do meio)"
    else:
        m = RG.motivo_vao(b3(a), b3(c), "linha")
        if m is None: m = predio_no_vao(b3(a), b3(c))
    CACHE[k] = m; return m

def tenta(x, protegido=None):
    """Plano de remoção de x no grafo de agora: (pares [(caminho novo)], órfãos) ou None."""
    if x in FIXO or x in SAI: return None
    nb = list(G[x])
    if not nb: return None
    # pares em linha reta (máximo de pares disjuntos válidos); grau <= 5 -> força bruta
    cand = []
    for u, v in itertools.combinations(nb, 2):
        if v in G[u]: continue
        p = list(reversed(G[x][u])) + G[x][v][1:]
        if valido(p) is None: cand.append((u, v, p))
    melhor = []
    for r in range(min(len(cand), len(nb) // 2), 0, -1):
        for comb in itertools.combinations(cand, r):
            us = [w for c in comb for w in c[:2]]
            if len(us) == len(set(us)): melhor = list(comb); break
        if melhor: break
    usados = {w for c in melhor for w in c[:2]}
    for u in nb:
        if u not in usados and len(G[u]) < 2: return None        # ficaria sem fio
    if protegido is not None and x in protegido and not melhor: return None   # não "comer" a linha pela ponta
    return melhor

def tira(x, plano, motivo):
    for u, v, p in plano:
        G[u][v] = p; G[v][u] = list(reversed(p))
    for u in list(G[x]): del G[u][x]
    G[x] = {}; SAI[x] = motivo

# ---------------- 1) linhas (ruas): caminhos que seguem reto pelos cruzamentos (em cada poste, o vão que menos vira, < 35°).
#    Em cada linha, "um sim, um não": tenta tirar o 1º (se for ponta solta) ou o 2º, pula o seguinte, e assim por diante.
def ang(a, x, c):
    (ax, az), (xx, xz_), (cx, cz) = xz(a), xz(x), xz(c)
    u = (xx - ax, xz_ - az); v = (cx - xx, cz - xz_)
    nu, nv = math.hypot(*u) or 1e-6, math.hypot(*v) or 1e-6
    return math.degrees(math.acos(max(-1, min(1, (u[0] * v[0] + u[1] * v[1]) / (nu * nv)))))
def linhas():
    usado = set(); out = []
    def segue(c):
        while True:
            x, prev = c[-1], c[-2]
            op = [(ang(prev, x, w), w) for w in G[x] if frozenset((x, w)) not in usado and w != prev]
            op = [o for o in op if o[0] < 35]
            if not op: return c
            _, w = min(op); usado.add(frozenset((x, w))); c.append(w)
            if w == c[0]: return c
    ordem = sorted(NOS, key=lambda n: (len(G[n]) == 2, n))       # começa pelas pontas e cruzamentos
    for s in ordem:
        for v in sorted(G[s]):
            if frozenset((s, v)) in usado: continue
            usado.add(frozenset((s, v))); c = segue([s, v])
            # estende para trás a partir de s
            r = segue([c[1], c[0]]) if len(c) > 1 else [s]
            out.append(list(reversed(r)) + c[2:] if len(r) > 2 else c)
    return sorted(out, key=lambda c: -len(c))
PROT = set()
LINHAS = linhas()
for c in LINHAS:
    if len(G[c[-1]]) == 1 and len(G[c[0]]) != 1: c.reverse()
    i = 0 if (len(G[c[0]]) == 1 and c[0] not in FIXO) else 1
    while i < len(c):
        x = c[i]
        if x in SAI or x in FIXO: i += 1; continue
        pl = tenta(x)
        ehfolha = len(G[x]) == 1
        if pl is not None and (pl or ehfolha):
            tira(x, pl, "linha: um sim, um não" if pl else "ponta da linha (folha)")
            for u, v, p in pl: PROT |= {u, v}
            # amontoados: o próximo também sai se o vão novo ainda couber (vãos curtos)
            if 0 < i + 1 < len(c) - 1 and c[i + 1] not in FIXO and c[i + 1] not in SAI:
                pl2 = tenta(c[i + 1])
                if pl2:
                    tira(c[i + 1], pl2, "linha: amontoados (vãos curtos)")
                    for u, v, p in pl2: PROT |= {u, v}
                    i += 1
            i += 2
        else:
            i += 1
n1 = len(SAI)
# ---------------- 2) cruzamentos e o que sobrou (grau >= 3 primeiro), sem comer linha pela ponta
for x in sorted([n for n in NOS if n not in SAI], key=lambda n: (-len(G[n]), n)):
    if x in SAI: continue
    pl = tenta(x, PROT)
    if pl is not None and (pl or len(G[x]) >= 3):
        tira(x, pl, "cruzamento: linha reta emendada, ramo que fica com outro vão")
        for u, v, p in pl: PROT |= {u, v}
n2 = len(SAI)
# ---------------- 3) pares soltos (2 postes ligados só um ao outro, nenhum outro vão): os dois saem juntos com o vão, desde que
#    fique outro poste de energia a <= PERTO m de cada um (a rua não fica sem poste; é poste amontoado).
PERTO = float(os.environ.get("PERTO", "45"))
for x in sorted(NOS):
    if x in SAI or x in FIXO or len(G[x]) != 1: continue
    u = list(G[x])[0]
    if u in FIXO or len(G[u]) != 1: continue
    resto = [n for n in NOS if n not in SAI and n not in (x, u) and (len(G[n]) >= 2 or n in FIXO)]
    if all(any(math.dist(xz(q), xz(n)) <= PERTO for n in resto) for q in (x, u)):
        p = G[x][u]; del G[x][u]; del G[u][x]
        SAI[x] = SAI[u] = "par solto (só ligados um ao outro), com outro poste de energia perto"
n3 = len(SAI)
DIAG = collections.Counter()
for x in NOS:
    if x in SAI or x in FIXO or len(G[x]) != 2: continue
    u, v = list(G[x]); p = list(reversed(G[x][u])) + G[x][v][1:]
    m = valido(p) or ("vizinho já emendado" if (u in PROT or v in PROT) else "ok mas alternância")
    DIAG[re.sub(r"[\d.,]+", "#", m)] += 1
print("grau 2 que ficam, por quê:", DIAG.most_common(12))

# ---------------- conferências do plano
fica = [n for n in NOS if n not in SAI]
semfio = [n for n in fica if not G[n]]
novos = {}
for a in G:
    for b, p in G[a].items():
        if len(p) > 2 and a < b: novos[(a, b)] = p
tot_re = [n for n in NOS if not n.startswith("Vila:")]; tot_v = [n for n in NOS if n.startswith("Vila:")]
sai_re = [n for n in SAI if not n.startswith("Vila:")]; sai_v = [n for n in SAI if n.startswith("Vila:")]
L = sorted(math.dist(xz(a), xz(b)) for a, b in novos)
txt = []
w = txt.append
w(f"PLANO postes de energia 06/12 — LMAX {LMAX} m, OFF {OFF} m")
w(f"rede RE (+LN+I11): {len(tot_re)} postes, saem {len(sai_re)} ({100 * len(sai_re) / len(tot_re):.1f} %)")
w(f"rede Vila: {len(tot_v)} postes, saem {len(sai_v)} ({100 * len(sai_v) / max(1, len(tot_v)):.1f} %)")
w(f"total: {len(NOS)} postes de energia, saem {len(SAI)} ({100 * len(SAI) / len(NOS):.1f} %), ficam {len(fica)}")
w(f"passo 1 (linhas) {n1}, passo 2 (cruzamentos) {n2 - n1}, passo 3 (pares soltos) {n3 - n2}")
w(f"postes que ficam sem fio: {len(semfio)} {semfio[:10]}")
w(f"vãos novos (emendados): {len(novos)}; comprimento min {L[0] if L else 0:.1f} mediana {L[len(L)//2] if L else 0:.1f} max {L[-1] if L else 0:.1f} m")
w("motivos: " + str(collections.Counter(SAI.values())))
for (a, b), p in sorted(novos.items()): w(f"  VÃO {a} – {b}: {math.dist(xz(a), xz(b)):.1f} m pelo caminho {' > '.join(p)}")
open(os.path.join(AQUI, "plano.txt"), "w", encoding="utf-8").write("\n".join(txt) + "\n")
print("\n".join(txt[:9]))
json.dump(dict(sai=SAI, novos=[dict(a=a, b=b, caminho=p) for (a, b), p in sorted(novos.items())], LMAX=LMAX, OFF=OFF, ESTICA=ESTICA),
          open(os.path.join(AQUI, "plano_rede.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
if os.environ.get("DIAG2"):
    D = collections.Counter()
    for x in NOS:
        if x in SAI: continue
        if x in FIXO: D["fixo"] += 1; continue
        d = len(G[x]); nb = list(G[x])
        if d == 1: D[f"folha (vizinho grau {len(G[nb[0]])}, {'emendado' if x in PROT else 'orig'})"] += 1; continue
        ms = []
        for u, v in itertools.combinations(nb, 2):
            p = list(reversed(G[x][u])) + G[x][v][1:]; ms.append(re.sub(r"\(.*", "", valido(p) or "ok"))
        D[f"grau {d}: " + ",".join(sorted(set(ms)))] += 1
    for k, v in D.most_common(25): print(v, k)
if os.environ.get("DIAG3"):
    vis = set()
    T = collections.Counter()
    for x in NOS:
        if x in SAI or len(G[x]) != 1: continue
        u = list(G[x])[0]
        if len(G[u]) == 1 and frozenset((x, u)) not in vis:
            vis.add(frozenset((x, u))); p = G[x][u]
            T[(NOS[x]["tipo"], NOS[u]["tipo"], len(p) > 2)] += 1
            if len(vis) <= 12: print("par:", x, u, f"{math.dist(xz(x), xz(u)):.1f} m", "caminho", p, "orig grau", len(VIZ.get(x, ())), len(VIZ.get(u, ())))
    print(T)
