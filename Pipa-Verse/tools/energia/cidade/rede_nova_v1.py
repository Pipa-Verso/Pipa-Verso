# [19/10/2026] Rede elétrica da Reelo City — PROPOSTA (só planta, nada muda no Blender/Unity).
# Entradas: tools/malha/malha.json (ruas aprovadas e integradas), cena_objs.json / cena_energia.json / fios_hoje.json
# (lidos da cena salva ReeloCity.unity por ler_cena.py e ler_cena2.py).
# Padrão (concessionárias BR, ABNT NBR 15688 / NBR 5410 e normas de distribuição tipo CEMIG ND-2.1, Enel/Light):
#   LT 138 kV em torres metálicas treliçadas -> Subestação 138/13,8 kV -> 4 alimentadores 13,8 kV (primária, 3 fases na cruzeta)
#   -> transformadores de poste 75/112,5 kVA -> rede secundária BT multiplexada 127/220 V -> ramal de ligação (≤ 30 m) em cada casa.
#   Poste de concreto DT 11–12 m (MT) e 9–10 m (só BT), vão 30–40 m; luminária LED no mesmo poste; fibra/telefone 1,5 m abaixo da BT.
# Saída: rede_nova.json + estatísticas (desenho em plantas.py)
import json, math, os, re
from collections import defaultdict
import numpy as np
from shapely.geometry import Polygon, Point, LineString, MultiPolygon
from shapely.ops import unary_union, nearest_points
from shapely.strtree import STRtree

AQUI = os.path.dirname(os.path.abspath(__file__))
J = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/malha/malha.json", encoding="utf-8"))
VAO = 35.0          # vão máximo entre postes (m)
RAMAL_MAX = 30.0    # ramal de ligação máximo (m)
CASAS_TRAFO = 40    # casas por transformador (≈ 2 kVA diversificado por casa -> 75–112,5 kVA)
BT_RAIO = 160.0     # alcance do circuito BT a partir do trafo (m, queda de tensão)
SE = (1072.0, 236.0)                       # Subestação Reelo: fora da Perimetral, a leste da rotatória da Av. Central
LT_ENTRADA = [(1560.0, 420.0), (1420.0, 360.0), (1290.0, 310.0), (1170.0, 270.0)]   # torres vindo do morro a leste

def malha_pol(chaves):
    ps = []
    for k in chaves:
        v, t = J[k]["v"], J[k]["t"]
        for tri in t:
            p = Polygon([(v[a][0], v[a][1]) for a in tri])
            if p.area > 1e-4: ps.append(p)
    return unary_union(ps).buffer(0.05).buffer(-0.05)
ASF = malha_pol([k for k in J if k.startswith("Asfalto")])
CAL = malha_pol([k for k in J if k.startswith("Calcada")])
CANT = malha_pol(["Canteiros_centrais"])
print("asfalto", round(ASF.area), "m²; calçada", round(CAL.area), "m²")

# ---------- prédios (pegadas lidas da cena) ----------
O = json.load(open(os.path.join(AQUI, "cena_objs.json"), encoding="utf-8"))
NAO = re.compile(r"poste|fio|ramal|arvore|tree|veg|chao|terreno|grama|morro|floresta|planta|vaso|banco|lixeira|placa|pedra|arbusto|palmeira|muro|cerca|grade|canteiro|piso|degrau|escada|calcada|meio_fio|guia|lago|agua|deck|trilha|ponte|passarela", re.I)
pecas = []
for o in O:
    if not o["c"] or o["c"].startswith(("carro_", "Digo", "Fundo_lago", "MalhaViaria")): continue
    if o["y1"] - o["y0"] < 2.5 or NAO.search(o["n"]) or NAO.search(o["c"]): continue
    p = Polygon(o["pe"]).buffer(0)
    if 6 < p.area < 4000: pecas.append((p, o["y1"] - o["y0"], o["c"]))
pred = unary_union([p for p, _, _ in pecas])
predios = [g for g in (pred.geoms if hasattr(pred, "geoms") else [pred]) if g.area >= 15]
alt = []
arv = STRtree([p for p, _, _ in pecas])
for g in predios:
    hs = [pecas[i][1] for i in arv.query(g) if pecas[i][0].intersects(g)]
    alt.append(max(hs) if hs else 3)
print(len(predios), "prédios (pegadas unidas)")
PRED = unary_union(predios)

# ---------- rede existente ----------
P = json.load(open(os.path.join(AQUI, "cena_energia.json"), encoding="utf-8"))
F = json.load(open(os.path.join(AQUI, "fios_hoje.json"), encoding="utf-8"))
def tipo_poste(p):
    n, c = p["nome"], p["caminho"]
    if n.startswith("PosteEnergia_LN") or ("Vila_Rua" in c and re.match(r"Poste", n)): return "energia"
    if re.match(r"(Poste|OF_poste|Praca_redonda_poste)", n): return "luz"
    return None
existentes = [dict(p, tipo=tipo_poste(p)) for p in P if tipo_poste(p)]
fios_pts = [(v[0], v[1]) for f in F for v in f["v"][::6]]
area_servida = unary_union([Point(x, y).buffer(RAMAL_MAX) for x, y in fios_pts[::3]]) if fios_pts else Polygon()

# ---------- postes novos ao longo dos eixos ----------
def meia_largura(x, y, nx, ny, lado):
    """distância do eixo até a borda do asfalto andando na normal (lado = +1/-1); None se não acha"""
    dentro = False
    for k in range(1, 120):
        d = k * 0.25; q = Point(x + lado * nx * d, y + lado * ny * d)
        if ASF.contains(q): dentro = True
        elif dentro or d > 3: return d
    return None
def amostrar(pts, passo):
    L = LineString(pts); n = max(1, int(math.ceil(L.length / passo)))
    return L, [L.interpolate(i * L.length / n) for i in range(n + 1)]
postes, vaos = [], []           # poste: x,y,classe,linha ; vao: i,j,tipo
def novo_poste(x, y, cls, linha, canteiro=False):
    for i, q in enumerate(postes):
        if (q["x"] - x) ** 2 + (q["y"] - y) ** 2 < 5.0 ** 2: return i
    postes.append({"x": round(x, 2), "y": round(y, 2), "cls": cls, "linha": linha, "canteiro": canteiro, "carga": 0, "trafo": False}); return len(postes) - 1
def lado_casas(L, nx_ny_amostras):
    soma = {1: 0.0, -1: 0.0}
    for (x, y, nx, ny) in nx_ny_amostras:
        for lado in (1, -1):
            faixa = LineString([(x + lado * nx * 4, y + lado * ny * 4), (x + lado * nx * 30, y + lado * ny * 30)])
            if faixa.intersects(PRED): soma[lado] += 1
    return 1 if soma[1] >= soma[-1] else -1
linhas = []
for ei, e in enumerate(J["_eixos"]):
    pts = [tuple(p) for p in e["pts"]]
    if len(pts) < 2: continue
    L, amostras = amostrar(pts, VAO)
    if L.length < 12: continue
    normais = []
    for q in amostras:
        d = L.project(q); a = L.interpolate(max(0, d - 1)); b = L.interpolate(min(L.length, d + 1))
        tx, ty = b.x - a.x, b.y - a.y; n = math.hypot(tx, ty) or 1; normais.append((q.x, q.y, -ty / n, tx / n))
    no_canteiro = sum(CANT.contains(Point(x, y)) for x, y, _, _ in normais) > len(normais) * 0.4
    lados = []
    if no_canteiro: lados.append(("canteiro", 0))                      # avenida com canteiro: MT + luz dupla no meio
    if e["classe"] == "avenida" and not no_canteiro: lados.append(("lado", lado_casas(L, normais)))
    if e["classe"] != "avenida" or no_canteiro:
        lados.append(("lado", lado_casas(L, normais)))                  # BT do lado das casas
    for tipo, lado in lados:
        seq = []
        for (x, y, nx, ny) in normais:
            if tipo == "canteiro":
                q = Point(x, y)
                if not CANT.contains(q): continue                       # cruzamento: canteiro abre
                px, py = x, y
            else:
                d = meia_largura(x, y, nx, ny, lado)
                if d is None: continue
                px, py = x + lado * nx * (d + 0.5), y + lado * ny * (d + 0.5)
                q = Point(px, py)
                if ASF.contains(q) or PRED.buffer(0.8).contains(q): continue
            seq.append(novo_poste(px, py, e["classe"], ei, canteiro=(tipo == "canteiro")))
        for a, b in zip(seq, seq[1:]):
            if a != b:
                d = math.dist((postes[a]["x"], postes[a]["y"]), (postes[b]["x"], postes[b]["y"]))
                if d < VAO * 2.2: vaos.append([a, b, "BT"])
        linhas.append(seq)
# liga as pontas das linhas entre si (esquinas / travessias), vão ≤ 40 m
XY = np.array([[p["x"], p["y"]] for p in postes])
ja = {(min(a, b), max(a, b)) for a, b, _ in vaos}
for seq in linhas:
    for ponta in (seq[:1] + seq[-1:]):
        d = np.hypot(XY[:, 0] - XY[ponta, 0], XY[:, 1] - XY[ponta, 1])
        for j in np.argsort(d)[1:6]:
            if d[j] > 40: break
            k = (min(ponta, j), max(ponta, j))
            if k in ja or j in seq: continue
            seg = LineString([XY[ponta], XY[j]])
            if seg.crosses(PRED) or seg.within(PRED): continue
            vaos.append([int(ponta), int(j), "BT"]); ja.add(k); break
print(len(postes), "postes novos,", len(vaos), "vãos")

# ---------- consumidores e ramais ----------
arvp = STRtree([Point(p["x"], p["y"]) for p in postes])
ramais, sem_rede, grandes = [], [], []
for g, h in zip(predios, alt):
    if g.intersects(area_servida) and area_servida.contains(g.centroid): continue      # Vila / Laje Nova já ligadas
    grande = g.area > 700 or h > 16
    perto = [i for i in arvp.query(g.buffer(RAMAL_MAX))]
    melhor = None
    for i in perto:
        q = Point(postes[i]["x"], postes[i]["y"]); a, b = nearest_points(q, g.exterior); d = q.distance(b)
        if d <= RAMAL_MAX and (melhor is None or d < melhor[0]): melhor = (d, i, (b.x, b.y))
    if melhor is None: sem_rede.append(g.centroid); continue
    d, i, alvo = melhor
    postes[i]["carga"] += 1 if not grande else 0
    if grande: grandes.append({"poste": i, "xy": alvo, "area": round(g.area), "h": round(h, 1)}); postes[i]["trafo"] = True
    ramais.append({"de": i, "ate": [round(alvo[0], 2), round(alvo[1], 2)], "grande": grande})
print(len(ramais), "ramais;", len(sem_rede), "prédios sem poste a ≤30 m;", len(grandes), "grandes consumidores (trafo próprio)")

# ---------- grafo, transformadores ----------
adj = defaultdict(list)
for a, b, _ in vaos:
    d = math.dist(XY[a], XY[b]); adj[a].append((b, d)); adj[b].append((a, d))
import heapq
def dijkstra(fontes, limite=1e9):
    dist = {s: 0.0 for s in fontes}; pai = {s: None for s in fontes}; h = [(0.0, s) for s in fontes]
    while h:
        d, u = heapq.heappop(h)
        if d > dist.get(u, 1e18) or d > limite: continue
        for v, w in adj[u]:
            nd = d + w
            if nd < dist.get(v, 1e18): dist[v] = nd; pai[v] = u; heapq.heappush(h, (nd, v))
    return dist, pai
carga = {i: p["carga"] for i, p in enumerate(postes) if p["carga"]}
trafos = [i for i, p in enumerate(postes) if p["trafo"]]
falta = dict(carga)
while falta:
    melhor = None
    for c in list(falta)[:: max(1, len(falta) // 300)] + list(falta):
        dist, _ = dijkstra([c], BT_RAIO)
        tot = sum(falta[k] for k in dist if k in falta)
        if melhor is None or tot > melhor[0]: melhor = (tot, c, dist)
    tot, c, dist = melhor
    # centro de carga do grupo -> poste que minimiza a soma das distâncias
    grupo = sorted([k for k in dist if k in falta], key=lambda k: dist[k])
    acum, sel = 0, []
    for k in grupo:
        if acum + falta[k] > CASAS_TRAFO and sel: break
        sel.append(k); acum += falta[k]
    melhor_t = min(sel, key=lambda k: sum(dijkstra([k], BT_RAIO * 2)[0].get(s, 1e6) * falta[s] for s in sel))
    trafos.append(melhor_t); postes[melhor_t]["trafo"] = True
    for k in sel: falta.pop(k, None)
print(len(trafos), "transformadores")

# ---------- primária 13,8 kV: árvore mínima de caminhos a partir da SE ----------
# ponto de entrada: poste mais próximo da SE; alimentadores = 4 primeiras ramificações por setor da cidade
ent = int(np.argmin(np.hypot(XY[:, 0] - SE[0], XY[:, 1] - SE[1])))
# canteiro (avenidas) mais barato -> a primária anda pelas avenidas, como numa cidade real
adj_mt = defaultdict(list)
for a, b, _ in vaos:
    d = math.dist(XY[a], XY[b]) * (0.55 if (postes[a]["canteiro"] and postes[b]["canteiro"]) else 1.0)
    adj_mt[a].append((b, d)); adj_mt[b].append((a, d))
dist = {ent: 0.0}; pai = {ent: None}; h = [(0.0, ent)]
while h:
    d, u = heapq.heappop(h)
    if d > dist[u]: continue
    for v, w in adj_mt[u]:
        if d + w < dist.get(v, 1e18): dist[v] = d + w; pai[v] = u; heapq.heappush(h, (d + w, v))
mt = set()
inalcancaveis = [t for t in trafos if t not in dist]
for t in trafos:
    u = t
    while u is not None and pai.get(u) is not None:
        mt.add((min(u, pai[u]), max(u, pai[u]))); u = pai[u]
# setor (alimentador) de cada trafo: 4 setores da cidade
def setor(x, y):
    if x < 180 and y < 188: return "AL-01 Vila/Arena oeste"
    if x < 560 and y >= 188: return "AL-02 Laje Nova/Centro"
    if x >= 560 and y >= 188: return "AL-03 Parque/Leste"
    return "AL-04 Praça/Arena"
for v in vaos:
    k = (min(v[0], v[1]), max(v[0], v[1]))
    if k in mt: v[2] = "MT"
# ligação das redes existentes (Vila e Laje Nova) ao poste novo mais próximo, com trafo de interligação
lig = []
for nome, filtro in (("Vila", lambda p: "Vila" in p["caminho"]), ("Laje Nova", lambda p: "LajeNova" in p["caminho"])):
    ex = [p for p in existentes if p["tipo"] == "energia" and p["ativo"] and filtro(p)]
    melhor = None
    for p in ex:
        d = np.hypot(XY[:, 0] - p["x"], XY[:, 1] - p["z"]); j = int(np.argmin(d))
        if melhor is None or d[j] < melhor[0]: melhor = (float(d[j]), j, p)
    if melhor: lig.append({"rede": nome, "de": melhor[1], "ate": [melhor[2]["x"], melhor[2]["z"]], "dist": round(melhor[0], 1)})
saida = {"SE": SE, "LT": LT_ENTRADA, "entrada": ent, "postes": postes, "vaos": vaos, "ramais": ramais, "trafos": trafos,
         "grandes": grandes, "sem_rede": [[round(p.x, 1), round(p.y, 1)] for p in sem_rede], "ligacoes_existentes": lig,
         "setores": {str(t): setor(XY[t][0], XY[t][1]) for t in trafos}, "inalcancaveis": inalcancaveis,
         "existentes": [{"x": p["x"], "y": p["z"], "tipo": p["tipo"], "ativo": p["ativo"], "nome": p["nome"], "caminho": p["caminho"]} for p in existentes],
         "predios": [[list(map(lambda c: [round(c[0], 2), round(c[1], 2)], g.exterior.coords))] for g in predios]}
json.dump(saida, open(os.path.join(AQUI, "rede_nova.json"), "w", encoding="utf-8"), ensure_ascii=False, default=lambda o: o.item() if hasattr(o, "item") else str(o))
print("MT", sum(v[2] == "MT" for v in vaos), "vãos; BT", sum(v[2] == "BT" for v in vaos), "; trafos sem caminho da SE:", len(inalcancaveis), "; ligações:", lig)
