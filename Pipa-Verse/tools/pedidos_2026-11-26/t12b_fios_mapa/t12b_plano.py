# T12b (26/11/2026): a MESMA regra do T12 (t02_t12_fios/t12_regra.py, importada sem mudar) aplicada a TODAS as redes de cabo da
# ReeloCity: Vila (Fios_NN_MM + Ramal_Casa_*), Laje Nova (Fios_LN_* + Ramal_LN_*) e os 2 vãos de ligação da RE (Fios_RE_ligacao_*),
# e conferida também na RE inteira (para achar o que o plano do anterior deixou nas rampas/viadutos da foto).
# Diferença de DADO (não de regra) em relação ao anterior: as redes antigas não têm plano (rede_nova.json), então
#   - pontas = fixações lidas da MALHA do cabo (pontas.py); a base de cada poste = chão sob a ponta;
#   - chão = maior entre o piso das ruas/calçadas (triângulos de tools/malha/malha.json, com o tabuleiro das rampas) e o terreno
#     (altura_grade.npz, menor dos 4 nós em volta, para não inventar chão alto junto do paredão);
#   - R4 (cabo ≥ 4,5 m) medido no CABO REAL: menor z da malha em 16 faixas do vão menos o chão ali (pega cabo que passa por
#     dentro do tabuleiro do viaduto);
#   - passo: rede antiga não diz qual vão é linha/esquina/ilha. Vão que atravessa a PRÓPRIA rua (o eixo mais perto de uma das
#     pontas) só fica se for a única ligação daquela parte da rede (ponte no grafo = passo 'ilha'); vão que atravessa OUTRA rua
#     em ângulo reto só fica se seguir a própria rua (≤ 30° do eixo dela = passo 'linha'), senão é esquina atravessando.
import pickle, json, math, re, sys, collections, numpy as np, networkx as nx
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios")
import t12_regra as R
from shapely.geometry import LineString, Point
P = pickle.load(open("pontas.pkl", "rb"))
J = R.J
# ---- piso das ruas/calçadas (com rampas e tabuleiros) em grade de 2 m
CEL = 2.0; GRADE = collections.defaultdict(list); TRI = []
for k in J:
    if not k.startswith(("Asfalto", "Calcada", "Canteiros", "Ilhas")): continue
    v = np.array(J[k]["v"], float)
    if v.shape[1] < 3: continue
    for t in J[k]["t"]:
        T = v[list(t)]; TRI.append(T); n = len(TRI) - 1
        x0, y0 = np.floor(T[:, :2].min(0) / CEL).astype(int); x1, y1 = np.floor(T[:, :2].max(0) / CEL).astype(int)
        for i in range(x0, x1 + 1):
            for j in range(y0, y1 + 1): GRADE[(i, j)].append(n)
def piso(x, y):
    "maior z do piso de rua/calçada em (x, y), ou None"
    best = None
    for n in GRADE.get((int(math.floor(x / CEL)), int(math.floor(y / CEL))), ()):
        A, B, C = TRI[n]; d = (B[1] - C[1]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[1] - C[1])
        if abs(d) < 1e-12: continue
        l1 = ((B[1] - C[1]) * (x - C[0]) + (C[0] - B[0]) * (y - C[1])) / d; l2 = ((C[1] - A[1]) * (x - C[0]) + (A[0] - C[0]) * (y - C[1])) / d
        l3 = 1 - l1 - l2
        if min(l1, l2, l3) < -1e-6: continue
        z = l1 * A[2] + l2 * B[2] + l3 * C[2]; best = z if best is None else max(best, z)
    return best
def terreno4(x, y):
    i = np.searchsorted(R.GY[:, 0], y); j = np.searchsorted(R.GX[0, :], x)
    zs = [R.GZ[a, b] for a in (max(i - 1, 0), min(i, R.GY.shape[0] - 1)) for b in (max(j - 1, 0), min(j, R.GX.shape[1] - 1))]
    zs = [z for z in zs if z == z]; return min(zs) if zs else -1e9
def chao(x, y):
    p = piso(x, y); t = terreno4(x, y); return max(t, p if p is not None else -1e9)
def eixo_mais_perto(p):
    q = Point(p[0], p[1]); return min(range(len(R.EIXOS)), key=lambda i: R.EIXOS[i].distance(q))
def ang_eixo(i, a, b):
    e = R.EIXOS[i]; m = Point((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); d = e.project(m)
    p0 = e.interpolate(max(0, d - 1)); p1 = e.interpolate(min(e.length, d + 1)); tx, ty = p1.x - p0.x, p1.y - p0.y; vx, vy = b[0] - a[0], b[1] - a[1]
    c = abs(tx * vx + ty * vy) / ((math.hypot(tx, ty) or 1) * (math.hypot(vx, vy) or 1)); return math.degrees(math.acos(min(1, c)))
def rede(nome):
    if nome.startswith("Fios_RE_ligacao"): return "RE_ligacao"
    if nome.startswith(("Fios_RE", "Ramal_RE")): return "RE"
    if nome.startswith(("Fios_LN", "Ramal_LN")): return "LajeNova"
    if nome.startswith(("Fios_", "Ramal_Casa", "ANTIGA_Ramal_Casa")): return "Vila"
    return "?"
# ---- base do poste: a ponta do cabo fica na cruzeta (até ~1 m para fora, sobre a rua); a regra é sobre a BASE do poste.
#      Cada ponta vai para o poste (Poste*/PosteEnergia*/Poste_RE*, raiz no setor gerado) mais perto a ≤ 2 m; sem poste = fica a ponta.
_d = pickle.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
POSTES = np.array([[o["W"][0, 3], o["W"][2, 3]] for o in _d if o["cena"].startswith("Perto") and o["raiz_poste"] and o["nome"] == o["raiz_poste"]])
from scipy.spatial import cKDTree
_KP = cKDTree(POSTES)
def base(p):
    d, i = _KP.query(p[:2]); return [POSTES[i][0], POSTES[i][1], p[2]] if d <= 2.0 else list(p)
# ---- avaliação de cada vão/ramal
res = {}
for nome, v in sorted(P.items()):
    A, B = base(v["A"]), base(v["B"]); zA, zB = chao(A[0], A[1]), chao(B[0], B[1])
    if nome.startswith("Ramal"):
        p, w = (A, B) if A[2] >= B[2] else (B, A); zp, zw = (zA, zB) if p is A else (zB, zA)
        m = R.motivo_ramal((p[0], p[1], zp), (w[0], w[1], zw)); res[nome] = dict(tipo="ramal", motivo=m, bA=A, bB=B); continue
    a, b = (A[0], A[1], zA), (B[0], B[1], zB)
    cl, la = R.classe_travessia(a, b)
    eA, eB = eixo_mais_perto(A), eixo_mais_perto(B); cruz = R.eixos_cruzados(a, b) if cl else []
    m = None; propria = False
    if cl == "dentro": m = f"passa por dentro da rua ({la:.1f} m sobre o asfalto sem atravessar)"
    elif cl == "diagonal": m = f"cruza a rua em diagonal ({la:.1f} m de asfalto)"
    elif cl == "reta":
        if any(i in (eA, eB) for i, _ in cruz): propria = True                          # outro lado da própria rua: decide no grafo
        elif min(ang_eixo(eA, a, b), ang_eixo(eB, a, b)) > 30: m = f"esquina atravessando a rua ({la:.1f} m de asfalto)"
    if m is None and not R.nivel_ok(a, b): m = f"nível diferente (Δz {abs(zA - zB):.1f} m em {math.dist(a[:2], b[:2]):.1f} m)"
    if m is None:
        f = min((q[2] - chao(q[0], q[1])) for q in v["perfil"][1:-1]) if len(v["perfil"]) > 2 else 99
        if f < R.ALT_MIN: m = f"cabo baixo ({f:.2f} m do chão/tabuleiro)"
    res[nome] = dict(tipo="vao", motivo=m, propria=propria, la=la, zA=zA, zB=zB, bA=A, bB=B)
# ---- outro lado da própria rua: fica só a ligação única (ponte do grafo da rede), a de menos asfalto primeiro
def no(p): return (round(p[0] / 1.2), round(p[1] / 1.2))
for rd in ("Vila", "LajeNova", "RE", "RE_ligacao"):
    G = nx.MultiGraph()
    vaos = [n for n in res if res[n]["tipo"] == "vao" and rede(n) == rd]
    for n in vaos:
        if res[n]["motivo"] is None: G.add_edge(no(res[n]["bA"]), no(res[n]["bB"]), key=n)
    for n in sorted([n for n in vaos if res[n]["motivo"] is None and res[n]["propria"]], key=lambda n: -res[n]["la"]):
        u, w = no(res[n]["bA"]), no(res[n]["bB"]); G.remove_edge(u, w, key=n)
        if nx.has_path(G, u, w): res[n]["motivo"] = f"liga com o outro lado da rua ({res[n]['la']:.1f} m de asfalto), já ligado pelo mesmo lado"
        else: G.add_edge(u, w, key=n)
    for n in vaos: res[n]["partes_depois"] = nx.number_connected_components(nx.Graph(G))
# ---- área da foto: rampas/viadutos (eixos que mudam de cota)
RAMPAS = [i for i, e in enumerate(J["_eixos"]) if len(e["pts"]) >= 2 and abs(e["z0"] - e["z1"]) > 1.0]
AREA = __import__("shapely.ops", fromlist=["unary_union"]).unary_union([R.EIXOS[i].buffer(12.0) for i in range(len(R.EIXOS)) if J["_eixos"][i]["nome"] in {J["_eixos"][k]["nome"] for k in RAMPAS}]) if RAMPAS else None
ant = set()
for l in open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios/t12_plano_unity.txt", encoding="utf-8"):
    c = l.strip().split("|")
    if c[0] == "V": ant.add(f"Fios_RE_{c[1]}_{c[2]}"); ant.add(f"Fios_RE_{c[2]}_{c[1]}")
    elif c[0] == "R": ant.add(f"Ramal_RE_{c[1]}")
# ---- saída
tab = collections.defaultdict(lambda: collections.Counter()); linhas = []; re_dif = []
for n, r in sorted(res.items()):
    rd = rede(n); t = "vãos" if r["tipo"] == "vao" else "ramais"; tab[(rd, t)]["hoje"] += 1
    mot = r["motivo"]
    if rd == "RE":
        if mot and n not in ant:
            mid = LineString([P[n]["A"][:2], P[n]["B"][:2]]).interpolate(0.5, normalized=True)
            if AREA is not None and AREA.contains(mid) and mot.startswith(("nível", "cabo baixo")): linhas.append((n, "rampa/viaduto (RE fora do plano do T12): " + mot)); tab[(rd, t)]["sai_t12b"] += 1
            else: re_dif.append((n, mot))
        tab[(rd, t)]["sai_t12_anterior" if n in ant else ("fica" if not mot else "reprovado_fora_rampa")] += 0
        if n in ant: tab[(rd, t)]["sai_t12_anterior"] += 1
        continue
    if mot: tab[(rd, t)]["sai"] += 1; tab[(rd, t)]["sai: " + mot.split("(")[0].strip()] += 1; linhas.append((n, mot))
    else: tab[(rd, t)]["fica"] += 1
json.dump({n: dict(r, rede=rede(n), A=[round(x, 2) for x in P[n]["A"]], B=[round(x, 2) for x in P[n]["B"]]) for n, r in res.items()},
          open("t12b_plano.json", "w", encoding="utf-8"), ensure_ascii=False, indent=0, default=float)
open("t12b_plano_unity.txt", "w", encoding="utf-8", newline="\n").write("".join(f"O|{n}|{m}\n" for n, m in linhas))
open("t12b_re_fora_rampa.txt", "w", encoding="utf-8", newline="\n").write("".join(f"{n}|{m}\n" for n, m in re_dif))
for k in sorted(tab): print(k, dict(tab[k]))
print("linhas para o aplicador:", len(linhas), "| RE reprovado fora das rampas e fora do plano do anterior (só relato):", len(re_dif))
